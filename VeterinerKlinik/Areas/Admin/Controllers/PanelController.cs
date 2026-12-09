using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin paneli ana sayfası: özet sayılar ve onay bekleyen randevular
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly AppDbContext _db;

    public PanelController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.BugunkuSayisi = await _db.Randevular.CountAsync(r => r.BaslangicZamani >= bugun
                                                                     && r.BaslangicZamani < bugun.AddDays(1)
                                                                     && r.Durum != RandevuDurumu.IptalEdildi
                                                                     && r.Durum != RandevuDurumu.Reddedildi);

        var bekleyenler = await _db.Randevular.AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Bekliyor)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderBy(r => r.BaslangicZamani)
            .Take(10)
            .ToListAsync();

        return View(bekleyenler);
    }
}
