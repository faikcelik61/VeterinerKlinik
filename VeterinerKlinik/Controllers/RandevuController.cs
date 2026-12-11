using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Hayvan sahibinin randevu işlemleri. Uygunluk ve çakışma kuralları IRandevuService içinde.
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRandevuService _randevuService;

    public RandevuController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
    {
        _db = db;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        var kullaniciId = KullaniciId;
        var randevular = await _db.Randevular.AsNoTracking()
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
        return View(randevular);
    }

    public async Task<IActionResult> Details(int id)
    {
        var kullaniciId = KullaniciId;
        var randevu = await _db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await SecenekleriDoldurAsync(model);
        if (model.HayvanSecenekleri.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvan");
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            var sonuc = await _randevuService.RandevuOlusturAsync(
                KullaniciId, model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value, baslangic, model.SahipNotu);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
            }

            // Servisin döndürdüğü neden (çakışma, müsait değil vb.) kullanıcıya gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, KullaniciId);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // Randevu formundaki jQuery bu adrese istek atıp boş saatleri doldurur.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? veterinerId)
    {
        var liste = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        return Json(liste.Select(h => new
        {
            veterinerId = h.VeterinerId,
            veterinerAdi = h.VeterinerAdi,
            saatler = h.Saatler.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
        }));
    }

    private async Task SecenekleriDoldurAsync(RandevuOlusturViewModel model)
    {
        var kullaniciId = KullaniciId;
        model.HayvanSecenekleri = await _db.EvcilHayvanlar.AsNoTracking()
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem($"{e.Ad} ({e.Tur})", e.Id.ToString()))
            .ToListAsync();

        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        model.HizmetSecenekleri = hizmetler
            .Select(h => new SelectListItem($"{h.Ad} - {h.SureDakika} dk - {h.Ucret:N2} ₺", h.Id.ToString()))
            .ToList();

        model.VeterinerSecenekleri = await _db.Veterinerler.AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem((v.Unvan ?? "") + " " + v.AdSoyad, v.Id.ToString()))
            .ToListAsync();
    }
}
