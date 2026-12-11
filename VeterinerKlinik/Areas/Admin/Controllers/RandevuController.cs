using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin tüm randevuları görür, filtreler, onaylar/reddeder ve silebilir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RandevuController : Controller
{
    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevuController(AppDbContext db, IRandevuService randevuService, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _randevuService = randevuService;
        _userManager = userManager;
    }

    // LINQ ile filtreleme: durum, hekim ve tarih aralığı
    public async Task<IActionResult> Index(RandevuDurumu? durum, int? veterinerId, DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);
        if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis.HasValue)
        {
            var bit = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        ViewBag.Veterinerler = await _db.Veterinerler.AsNoTracking().OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Durum = durum;
        ViewBag.VeterinerId = veterinerId;
        ViewBag.Baslangic = baslangic;
        ViewBag.Bitis = bitis;

        return View(await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? donus) => await DurumDegistir(id, RandevuDurumu.Onaylandi, donus);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? donus) => await DurumDegistir(id, RandevuDurumu.Reddedildi, donus);

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string? donus)
    {
        var sonuc = await _randevuService.DurumGuncelleAsync(id, yeniDurum, _userManager.GetUserId(User)!, adminMi: true);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus)) return Redirect(donus);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null) return NotFound();

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}
