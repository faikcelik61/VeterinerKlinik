using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Veteriner hekim paneli: hekim SADECE kendi randevularını görür, onaylar/reddeder ve muayene notu girer.
[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRandevuService _randevuService;

    public VeterinerPanelController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
    {
        _db = db;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    private async Task<Veteriner?> BenimKaydimAsync()
    {
        var kullaniciId = KullaniciId;
        return await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
    }

    public async Task<IActionResult> Index(RandevuDurumu? durum, bool gecmis = false)
    {
        var hekim = await BenimKaydimAsync();
        if (hekim == null) return View("HekimKaydiYok");

        var sorgu = _db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == hekim.Id)
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .AsQueryable();

        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);
        var bugun = DateTime.Today;
        sorgu = gecmis
            ? sorgu.Where(r => r.BaslangicZamani < bugun).OrderByDescending(r => r.BaslangicZamani)
            : sorgu.Where(r => r.BaslangicZamani >= bugun).OrderBy(r => r.BaslangicZamani);

        ViewBag.Hekim = hekim;
        ViewBag.Durum = durum;
        ViewBag.Gecmis = gecmis;
        return View(await sorgu.ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id) => await DurumDegistir(id, RandevuDurumu.Onaylandi);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id) => await DurumDegistir(id, RandevuDurumu.Reddedildi);

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum)
    {
        // Yetki kontrolü serviste: randevu bu hekime ait değilse hata döner.
        var sonuc = await _randevuService.DurumGuncelleAsync(id, yeniDurum, KullaniciId, adminMi: false);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var hekim = await BenimKaydimAsync();
        if (hekim == null) return Forbid();

        var randevu = await _db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == hekim.Id);
        if (randevu == null) return NotFound();

        var model = new MuayeneNotuViewModel
        {
            RandevuId = randevu.Id,
            Teshis = randevu.MuayeneNotu?.Teshis ?? string.Empty,
            Tedavi = randevu.MuayeneNotu?.Tedavi,
            Notlar = randevu.MuayeneNotu?.Notlar,
            RandevuOzeti = Ozet(randevu)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(MuayeneNotuViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(
            model.RandevuId, KullaniciId, adminMi: false, model.Teshis, model.Tedavi, model.Notlar);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private static string Ozet(Randevu r) =>
        $"{r.EvcilHayvan?.Ad} ({r.EvcilHayvan?.Tur}) - {r.Hizmet?.Ad} - {r.BaslangicZamani:dd.MM.yyyy HH:mm}";
}
