using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Veteriner hekim CRUD + müsaitlik saatleri yönetimi.
// Hekim eklenirken "Veteriner" rolünde bir giriş hesabı da açılır.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    // Detay sayfası aynı zamanda müsaitlik yönetim sayfasıdır.
    public async Task<IActionResult> Details(int id)
    {
        var hekim = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();

        ViewBag.YeniMusaitlik = new MusaitlikFormViewModel { VeterinerId = id };
        return View(hekim);
    }

    public async Task<IActionResult> Create()
    {
        var model = new VeterinerFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni hekim için şifre zorunludur.");
        if (await _userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile bir hesap zaten var.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        // 1) Giriş hesabı
        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors) ModelState.AddModelError(string.Empty, hata.Description);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }
        await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

        // 2) Hekim kaydı + çoka-çok seçimler
        var hekim = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            Unvan = model.Unvan,
            Telefon = model.Telefon,
            KullaniciId = kullanici.Id,
            Uzmanliklar = await _db.UzmanlikAlanlari.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync()
        };
        _db.Veterinerler.Add(hekim);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Hekim eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction(nameof(Details), new { id = hekim.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hekim = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = hekim.Id,
            AdSoyad = hekim.AdSoyad,
            Unvan = hekim.Unvan,
            Telefon = hekim.Telefon,
            Email = hekim.Kullanici?.Email ?? string.Empty,
            SeciliUzmanlikIdleri = hekim.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList()
        };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var hekim = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();

        var ayniEpostaliKullanici = await _userManager.FindByEmailAsync(model.Email);
        if (ayniEpostaliKullanici != null && ayniEpostaliKullanici.Id != hekim.KullaniciId)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta başka bir hesapta kullanılıyor.");

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        hekim.AdSoyad = model.AdSoyad;
        hekim.Unvan = model.Unvan;
        hekim.Telefon = model.Telefon;

        // Çoka-çok ilişkileri güncelle: listeyi temizleyip seçilenleri ekliyoruz.
        hekim.Uzmanliklar.Clear();
        foreach (var u in await _db.UzmanlikAlanlari.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync())
            hekim.Uzmanliklar.Add(u);

        hekim.Hizmetler.Clear();
        foreach (var h in await _db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync())
            hekim.Hizmetler.Add(h);

        // Giriş hesabı bilgileri
        if (hekim.Kullanici != null)
        {
            hekim.Kullanici.AdSoyad = model.AdSoyad;
            hekim.Kullanici.PhoneNumber = model.Telefon;
            if (!string.Equals(hekim.Kullanici.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                await _userManager.SetEmailAsync(hekim.Kullanici, model.Email);
                await _userManager.SetUserNameAsync(hekim.Kullanici, model.Email);
            }
            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(hekim.Kullanici);
                await _userManager.ResetPasswordAsync(hekim.Kullanici, token, model.Sifre);
            }
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hekim = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(hekim);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hekim = await _db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = hekim.Kullanici;
        _db.Veterinerler.Remove(hekim);
        await _db.SaveChangesAsync();
        if (kullanici != null) await _userManager.DeleteAsync(kullanici);

        TempData["Basari"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Müsaitlik saatleri ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikFormViewModel model)
    {
        var hekimVar = await _db.Veterinerler.AnyAsync(v => v.Id == model.VeterinerId);
        if (!hekimVar) return NotFound();

        if (model.BitisSaati <= model.BaslangicSaati)
            TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        else if (await _db.Musaitlikler.AnyAsync(m => m.VeterinerId == model.VeterinerId && m.Gun == model.Gun
                                                      && m.BaslangicSaati < model.BitisSaati && m.BitisSaati > model.BaslangicSaati))
            TempData["Hata"] = "Bu aralık aynı gündeki başka bir müsaitlik aralığıyla çakışıyor.";
        else
        {
            _db.Musaitlikler.Add(new Musaitlik
            {
                VeterinerId = model.VeterinerId,
                Gun = model.Gun,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = model.BitisSaati
            });
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Müsaitlik aralığı eklendi.";
        }

        return RedirectToAction(nameof(Details), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m == null) return NotFound();

        var hekimId = m.VeterinerId;
        _db.Musaitlikler.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Details), new { id = hekimId });
    }

    private async Task SecenekleriDoldurAsync(VeterinerFormViewModel model)
    {
        model.UzmanlikSecenekleri = await _db.UzmanlikAlanlari.AsNoTracking().OrderBy(u => u.Ad)
            .Select(u => new SelectListItem { Value = u.Id.ToString(), Text = u.Ad })
            .ToListAsync();
        model.HizmetSecenekleri = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad)
            .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.Ad })
            .ToListAsync();
    }
}
