using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: veteriner hekimler (herkese açık)
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;

    public VeterinerlerController(AppDbContext db, IRandevuService randevuService)
    {
        _db = db;
        _randevuService = randevuService;
    }

    // GET api/veterinerler?uzmanlik=cerrahi&hizmetId=3
    // LINQ ile isteğe bağlı filtreleme
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> GetAll(string? uzmanlik, int? hizmetId)
    {
        var sorgu = _db.Veterinerler.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.ToLower().Contains(uzmanlik.ToLower())));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Unvan,
                v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(liste); // 200
    }

    // GET api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> GetById(int id)
    {
        var dto = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Unvan,
                v.Uzmanliklar.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (dto == null) return NotFound(new HataDto("Veteriner bulunamadı.")); // 404
        return Ok(dto);
    }

    // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10
    // Belirli bir tarihte, seçilen hizmet için boş saati olan hekimler
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int? hizmetId, DateOnly? tarih)
    {
        if (!hizmetId.HasValue || !tarih.HasValue)
            return BadRequest(new HataDto("hizmetId ve tarih (yyyy-MM-dd) parametreleri zorunludur.")); // 400

        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId.Value))
            return NotFound(new HataDto("Hizmet bulunamadı.")); // 404

        var liste = await _randevuService.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);

        var sonuc = liste
            .Where(h => h.Saatler.Count > 0)
            .OrderByDescending(h => h.Saatler.Count)
            .Select(h => new UygunHekimDto(h.VeterinerId, h.VeterinerAdi, h.Saatler.Count,
                h.Saatler.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();

        return Ok(sonuc);
    }
}
