using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Controllers.Api;

// REST API: hizmetler (herkese açık)
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerController : ControllerBase
{
    private readonly AppDbContext _db;

    public HizmetlerController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/hizmetler?maksUcret=1000
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> GetAll(decimal? maksUcret)
    {
        // Hizmet tablosu küçük olduğu için listeyi çekip ücret filtresini LINQ to Objects ile yapıyoruz
        // (SQLite decimal karşılaştırmasını doğal desteklemez).
        var hizmetler = await _db.Hizmetler.AsNoTracking().ToListAsync();

        var liste = hizmetler
            .Where(h => !maksUcret.HasValue || h.Ucret <= maksUcret.Value)
            .OrderBy(h => h.Ucret)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToList();
        return Ok(liste);
    }

    // GET api/hizmetler/2
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> GetById(int id)
    {
        var dto = await _db.Hizmetler.AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .FirstOrDefaultAsync();
        return dto == null ? NotFound(new HataDto("Hizmet bulunamadı.")) : Ok(dto);
    }
}
