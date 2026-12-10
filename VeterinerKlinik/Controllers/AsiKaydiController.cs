using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

// Evcil hayvanın aşı kayıtları için CRUD. Listeleme, hayvan detay sayfasında yapılır.
// YETKİ: Aşı kaydına, bağlı olduğu hayvanın sahibi üzerinden erişilir.
[Authorize(Roles = Roller.Uye)]
public class AsiKaydiController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AsiKaydiController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private async Task<EvcilHayvan?> HayvaniGetirAsync(int evcilHayvanId)
    {
        var kullaniciId = _userManager.GetUserId(User);
        return await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
    }

    private async Task<AsiKaydi?> KaydiGetirAsync(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);
        return await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == kullaniciId);
    }

    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await HayvaniGetirAsync(evcilHayvanId);
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvan.Id, YapildigiTarih = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        var hayvan = await HayvaniGetirAsync(kayit.EvcilHayvanId);
        if (hayvan == null) return NotFound();

        TarihKontrol(kayit);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(kayit);
        }

        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await KaydiGetirAsync(id);
        if (kayit == null) return NotFound();

        ViewBag.HayvanAdi = kayit.EvcilHayvan!.Ad;
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id) return BadRequest();

        var kayit = await KaydiGetirAsync(id);
        if (kayit == null) return NotFound();

        form.EvcilHayvanId = kayit.EvcilHayvanId;
        TarihKontrol(form);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = kayit.EvcilHayvan!.Ad;
            return View(form);
        }

        kayit.AsiAdi = form.AsiAdi;
        kayit.YapildigiTarih = form.YapildigiTarih;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await KaydiGetirAsync(id);
        if (kayit == null) return NotFound();
        return View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await KaydiGetirAsync(id);
        if (kayit == null) return NotFound();

        var hayvanId = kayit.EvcilHayvanId;
        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
    }

    private void TarihKontrol(AsiKaydi kayit)
    {
        if (kayit.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");
        if (kayit.SonrakiDozTarihi.HasValue && kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalıdır.");
    }
}
