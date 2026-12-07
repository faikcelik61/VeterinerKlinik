using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    // Ana sayfa: klinik bilgisi, hizmetler ve hekimler (herkese açık)
    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        ViewBag.Hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Veterinerler = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
