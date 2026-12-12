using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: üyenin randevuları. Randevu oluşturma kuralları MVC ile aynı servisten gelir.
[ApiController]
[Route("api/randevular")]
[Authorize(Roles = Roller.Uye)]
public class RandevularController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevularController(AppDbContext db, IRandevuService randevuService, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _randevuService = randevuService;
        _userManager = userManager;
    }

    // GET api/randevular?durum=Bekliyor
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> GetAll(RandevuDurumu? durum)
    {
        var kullaniciId = _userManager.GetUserId(User);
        var sorgu = _db.Randevular.AsNoTracking().Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);

        var liste = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .Select(r => new RandevuDto(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
                r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum.ToString()))
            .ToListAsync();
        return Ok(liste);
    }

    // GET api/randevular/7
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> GetById(int id)
    {
        var kullaniciId = _userManager.GetUserId(User);
        var dto = await _db.Randevular.AsNoTracking()
            .Where(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId)
            .Select(r => new RandevuDto(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
                r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum.ToString()))
            .FirstOrDefaultAsync();
        return dto == null ? NotFound(new HataDto("Randevu bulunamadı.")) : Ok(dto);
    }

    // POST api/randevular  -> 201 Created veya 400 Bad Request (çakışma nedeniyle)
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Create(RandevuOlusturDto dto)
    {
        // [ApiController] sayesinde geçersiz gövde otomatik 400 döner.
        var sonuc = await _randevuService.RandevuOlusturAsync(_userManager.GetUserId(User)!,
            dto.EvcilHayvanId!.Value, dto.HizmetId!.Value, dto.VeterinerId!.Value, dto.Baslangic!.Value, dto.Not);

        if (!sonuc.Basarili) return BadRequest(new HataDto(sonuc.Mesaj));

        var r = sonuc.Veri!;
        var cevap = new RandevuDto(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
            r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum.ToString());
        return CreatedAtAction(nameof(GetById), new { id = r.Id }, cevap);
    }
}
