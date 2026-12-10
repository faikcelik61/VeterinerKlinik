using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// Üyenin (hayvan sahibinin) kendi evcil hayvanları için CRUD.
// YETKİ: Her sorguda "SahipId == giriş yapan kullanıcı" şartı var. Adres çubuğunda id
// değiştirilse bile başkasının hayvanı bulunamaz ve 404 döner.
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksFotoBoyutu = 2 * 1024 * 1024; // 2 MB

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAsiService _asiService;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(AppDbContext db, UserManager<ApplicationUser> userManager, IAsiService asiService, IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _asiService = asiService;
        _env = env;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Sadece giriş yapan kullanıcının hayvanlarını döndüren temel sorgu
    private IQueryable<EvcilHayvan> BenimHayvanlarim()
    {
        var kullaniciId = KullaniciId;
        return _db.EvcilHayvanlar.Where(e => e.SahipId == kullaniciId);
    }

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await BenimHayvanlarim()
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .OrderBy(e => e.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await BenimHayvanlarim()
            .AsNoTracking()
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .Include(e => e.Randevular).ThenInclude(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        ViewBag.AsiTakvimi = await _asiService.AsiTakvimiGetirAsync(id, KullaniciId);
        return View(hayvan);
    }

    public IActionResult Create() => View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
    {
        // SahipId formdan gelmez, sunucuda atanır (kullanıcı başkası adına kayıt açamaz).
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        hayvan.SahipId = KullaniciId;
        DogumTarihiKontrol(hayvan);
        var fotoYolu = await FotografKaydetAsync(fotograf);

        if (!ModelState.IsValid) return View(hayvan);

        hayvan.FotografYolu = fotoYolu;
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await BenimHayvanlarim().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form, IFormFile? fotograf)
    {
        if (id != form.Id) return BadRequest();

        var hayvan = await BenimHayvanlarim().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        DogumTarihiKontrol(form);
        var fotoYolu = await FotografKaydetAsync(fotograf);

        if (!ModelState.IsValid)
        {
            form.FotografYolu = hayvan.FotografYolu;
            return View(form);
        }

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        if (fotoYolu != null) hayvan.FotografYolu = fotoYolu;

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await BenimHayvanlarim().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await BenimHayvanlarim().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return NotFound();

        var aktifRandevuVar = await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
            && r.BaslangicZamani > DateTime.Now);
        if (aktifRandevuVar)
        {
            TempData["Hata"] = "Bu hayvanın yaklaşan randevusu var. Önce randevuyu iptal ediniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void DogumTarihiKontrol(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        if (hayvan.DogumTarihi < DateOnly.FromDateTime(DateTime.Today.AddYears(-60)))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi geçersiz.");
    }

    // İsteğe bağlı fotoğraf: uzantı ve boyut kontrolü yapılır, rastgele adla wwwroot/uploads'a kaydedilir.
    private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError("fotograf", "Sadece JPG, PNG veya WEBP yükleyebilirsiniz.");
            return null;
        }
        if (dosya.Length > MaksFotoBoyutu)
        {
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            return null;
        }
        if (!ModelState.IsValid) return null;

        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await dosya.CopyToAsync(akis);
        return $"/uploads/{dosyaAdi}";
    }
}
