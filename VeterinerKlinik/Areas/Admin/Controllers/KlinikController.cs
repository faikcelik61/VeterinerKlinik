using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Uygulama tek klinik üzerinde çalışır; admin kliniğin bilgilerini ve çalışma saatlerini düzenler.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly AppDbContext _db;

    public KlinikController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati,HaftaSonuAcik")] Klinik form)
    {
        if (form.KapanisSaati <= form.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        if (!ModelState.IsValid) return View(form);

        var klinik = await _db.Klinikler.FirstOrDefaultAsync(k => k.Id == form.Id);
        if (klinik == null) return NotFound();

        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        klinik.HaftaSonuAcik = form.HaftaSonuAcik;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
