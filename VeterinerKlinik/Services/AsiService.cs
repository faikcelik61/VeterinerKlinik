using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public record AsiTakvimi(
    int EvcilHayvanId,
    string HayvanAdi,
    List<AsiKaydi> Gecmis,
    List<AsiKaydi> Yaklasan,
    List<AsiKaydi> Geciken);

public interface IAsiService
{
    Task<AsiTakvimi?> AsiTakvimiGetirAsync(int evcilHayvanId, string sahipId);
    Task<List<EvcilHayvan>> HayvanlariAdaGoreBulAsync(string hayvanAdi, string sahipId);
}

// Aşı geçmişi / yaklaşan aşı hesabı tek yerde.
// Evcil hayvan detay sayfası, REST API ve MCP "asi_takvimi" aracı bunu kullanır.
public class AsiService : IAsiService
{
    private readonly AppDbContext _db;

    public AsiService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AsiTakvimi?> AsiTakvimiGetirAsync(int evcilHayvanId, string sahipId)
    {
        // Yetki: sadece kendi hayvanı
        var hayvan = await _db.EvcilHayvanlar.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
        if (hayvan == null) return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var kayitlar = await _db.AsiKayitlari.AsNoTracking()
            .Where(a => a.EvcilHayvanId == evcilHayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        // Her aşı adı için en son kaydın "sonraki doz" tarihi önemlidir.
        var sonKayitlar = kayitlar
            .GroupBy(a => a.AsiAdi.Trim().ToLower())
            .Select(g => g.First())
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .ToList();

        var yaklasan = sonKayitlar
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        var geciken = sonKayitlar
            .Where(a => a.SonrakiDozTarihi < bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimi(hayvan.Id, hayvan.Ad, kayitlar, yaklasan, geciken);
    }

    public async Task<List<EvcilHayvan>> HayvanlariAdaGoreBulAsync(string hayvanAdi, string sahipId)
    {
        // SQLite'ın lower() fonksiyonu Türkçe harfleri (İ, Ş, Ğ...) bilmediği için
        // kullanıcının hayvanlarını çekip karşılaştırmayı Türkçe kültürle bellekte yapıyoruz.
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
            .Where(e => e.SahipId == sahipId)
            .ToListAsync();
        return hayvanlar
            .Where(e => string.Compare(e.Ad.Trim(), hayvanAdi.Trim(), tr, System.Globalization.CompareOptions.IgnoreCase) == 0)
            .ToList();
    }
}
