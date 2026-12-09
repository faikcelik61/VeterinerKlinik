using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Uzmanlık alanları CRUD (küçük hayvan, egzotik, cerrahi, dermatoloji...)
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikController : Controller
{
    private readonly AppDbContext _db;

    public UzmanlikController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.UzmanlikAlanlari.AsNoTracking()
            .Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(liste);
    }

    public IActionResult Create() => View(new UzmanlikAlani());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad")] UzmanlikAlani uzmanlik)
    {
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == uzmanlik.Ad))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid) return View(uzmanlik);

        _db.UzmanlikAlanlari.Add(uzmanlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik == null) return NotFound();
        return View(uzmanlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad")] UzmanlikAlani form)
    {
        if (id != form.Id) return BadRequest();
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == form.Ad && u.Id != id))
            ModelState.AddModelError(nameof(UzmanlikAlani.Ad), "Bu uzmanlık alanı zaten var.");
        if (!ModelState.IsValid) return View(form);

        var uzmanlik = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik == null) return NotFound();

        uzmanlik.Ad = form.Ad;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var uzmanlik = await _db.UzmanlikAlanlari.AsNoTracking()
            .Include(u => u.Veterinerler)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null) return NotFound();
        return View(uzmanlik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uzmanlik = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik == null) return NotFound();

        // Ara tablodaki (VeterinerUzmanliklari) bağlantılar otomatik silinir.
        _db.UzmanlikAlanlari.Remove(uzmanlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
