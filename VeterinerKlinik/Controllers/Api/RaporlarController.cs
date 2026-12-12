using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api;

// REST API: raporlama (sadece Admin)
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly AppDbContext _db;

    public RaporlarController(AppDbContext db)
    {
        _db = db;
    }

    // GET api/raporlar/hizmet-ozet?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy)
    [HttpGet("hizmet-ozet")]
    public async Task<ActionResult<RaporOzetDto>> HizmetOzet(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        var sorgu = _db.Randevular.AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi);

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis.HasValue)
        {
            var bit = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        // 1) Filtrelenmiş randevuları veritabanından sadece gereken alanlarla çek
        var kayitlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        // 2) LINQ GroupBy ile hizmet bazında say ve topla
        //    (SQLite decimal toplamayı desteklemediği için gruplama bellekte yapılır)
        var gruplar = kayitlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new
            {
                g.Key.HizmetId,
                Ad = g.Key.HizmetAdi,
                RandevuSayisi = g.Count(),
                TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Ciro: sadece tamamlanan randevuların ücreti
                Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
            })
            .ToList();

        var hizmetler = gruplar
            .OrderByDescending(g => g.RandevuSayisi)
            .Select(g => new HizmetRaporDto(g.HizmetId, g.Ad, g.RandevuSayisi, g.TamamlananSayisi, g.Ciro))
            .ToList();

        return Ok(new RaporOzetDto(baslangic, bitis,
            hizmetler.Sum(h => h.RandevuSayisi),
            hizmetler.Sum(h => h.Ciro),
            hizmetler));
    }
}
