using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public record UygunSlot(DateTime Baslangic, DateTime Bitis);
public record HekimUygunluk(int VeterinerId, string VeterinerAdi, List<UygunSlot> Saatler);

public interface IRandevuService
{
    Task<List<HekimUygunluk>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);
    Task<IslemSonucu<Randevu>> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic, string? sahipNotu = null);
    Task<IslemSonucu<Randevu>> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi);
    Task<IslemSonucu<Randevu>> IptalEtAsync(int randevuId, string sahipId);
    Task<IslemSonucu<MuayeneNotu>> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi, string teshis, string? tedavi, string? notlar);
}

// RANDEVU İŞ KURALLARI BURADA, TEK YERDE.
// MVC controller'ları, REST API ve MCP araçları randevu ile ilgili her şeyi bu servis üzerinden yapar.
public class RandevuService : IRandevuService
{
    private static readonly TimeSpan SlotAdimi = TimeSpan.FromMinutes(15);
    private readonly AppDbContext _db;

    public RandevuService(AppDbContext db)
    {
        _db = db;
    }

    // İptal edilebilir randevular: "Bekliyor" ve "Onaylandi".
    // (Zaman doluluğu hesabında bunlara ek olarak "Tamamlandi" da sayılır; Reddedildi/IptalEdildi saati boşaltır.)
    private static bool AktifMi(RandevuDurumu d) => d == RandevuDurumu.Bekliyor || d == RandevuDurumu.Onaylandi;

    private async Task<Klinik> KlinikGetirAsync() =>
        await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync() ?? new Klinik { Ad = "Klinik" };

    // Belirli bir gün ve hizmet için her hekimin boş başlangıç saatlerini hesaplar.
    public async Task<List<HekimUygunluk>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var sonuc = new List<HekimUygunluk>();
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return sonuc;

        var klinik = await KlinikGetirAsync();
        if (HaftaSonuMu(tarih.DayOfWeek) && !klinik.HaftaSonuAcik) return sonuc;

        // LINQ: bu hizmeti verebilen hekimler (isteğe bağlı tek hekim filtresi)
        var hekimSorgusu = _db.Veterinerler.AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        if (veterinerId.HasValue)
            hekimSorgusu = hekimSorgusu.Where(v => v.Id == veterinerId.Value);
        var hekimler = await hekimSorgusu.OrderBy(v => v.AdSoyad).ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var hekimIdleri = hekimler.Select(v => v.Id).ToList();

        // O gün bu hekimlerin dolu olduğu aralıklar (reddedilen ve iptal edilenler hariç)
        var doluAraliklar = await _db.Randevular.AsNoTracking()
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var simdi = DateTime.Now;

        foreach (var hekim in hekimler)
        {
            var saatler = new List<UygunSlot>();
            var gununAraliklari = hekim.Musaitlikler
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);

            foreach (var aralik in gununAraliklari)
            {
                // Hekimin aralığı ile klinik saatlerinin kesişimi
                var bas = Max(aralik.BaslangicSaati, klinik.AcilisSaati).ToTimeSpan();
                var bit = Min(aralik.BitisSaati, klinik.KapanisSaati).ToTimeSpan();

                for (var t = bas; t + sure <= bit; t += SlotAdimi)
                {
                    var slotBas = gunBasi + t;
                    var slotBit = slotBas + sure;
                    if (slotBas <= simdi) continue;

                    var cakisiyor = doluAraliklar.Any(d => d.VeterinerId == hekim.Id
                                                           && d.BaslangicZamani < slotBit
                                                           && d.BitisZamani > slotBas);
                    if (!cakisiyor) saatler.Add(new UygunSlot(slotBas, slotBit));
                }
            }

            sonuc.Add(new HekimUygunluk(hekim.Id, HekimAdi(hekim), saatler));
        }

        return sonuc;
    }

    public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId,
        int veterinerId, DateTime baslangic, string? sahipNotu = null)
    {
        // Yetki: hayvan bu kullanıcıya ait olmalı
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
        if (hayvan == null) return IslemSonucu<Randevu>.Hata("Evcil hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return IslemSonucu<Randevu>.Hata("Hizmet bulunamadı.");

        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim == null) return IslemSonucu<Randevu>.Hata("Veteriner hekim bulunamadı.");

        // Saniyeleri sıfırla
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);

        var hata = await UygunlukHatasiAsync(hizmet, hekim, evcilHayvanId, baslangic);
        if (hata != null) return IslemSonucu<Randevu>.Hata(hata);

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = hekim.Id,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = sahipNotu,
            OlusturmaTarihi = DateTime.Now
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        randevu.Hizmet = hizmet;
        randevu.Veteriner = hekim;
        randevu.EvcilHayvan = hayvan;
        return IslemSonucu<Randevu>.Ok(randevu, "Randevu talebiniz alındı. Onay bekliyor.");
    }

    // Randevu alınabilir mi? Alınamıyorsa nedenini döndürür, alınabiliyorsa null.
    private async Task<string?> UygunlukHatasiAsync(Hizmet hizmet, Veteriner hekim, int evcilHayvanId, DateTime baslangic)
    {
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var klinik = await KlinikGetirAsync();

        if (baslangic <= DateTime.Now)
            return "Geçmiş bir zamana randevu alınamaz.";

        if (bitis.Date != baslangic.Date)
            return "Randevu aynı gün içinde bitmelidir.";

        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return $"{HekimAdi(hekim)} '{hizmet.Ad}' hizmetini vermiyor.";

        if (HaftaSonuMu(baslangic.DayOfWeek) && !klinik.HaftaSonuAcik)
            return "Klinik hafta sonu kapalıdır.";

        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        if (basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            return $"Klinik çalışma saatleri {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} arasındadır. " +
                   $"Bu hizmet {hizmet.SureDakika} dakika sürdüğü için {bitSaat:HH\\:mm}'de biterdi.";

        var gunAraliklari = hekim.Musaitlikler.Where(m => m.Gun == baslangic.DayOfWeek).OrderBy(m => m.BaslangicSaati).ToList();
        if (!gunAraliklari.Any(m => m.BaslangicSaati <= basSaat && m.BitisSaati >= bitSaat))
        {
            var araliklar = gunAraliklari.Count == 0
                ? "bu gün çalışmıyor"
                : "müsait aralıkları: " + string.Join(", ", gunAraliklari.Select(m => $"{m.BaslangicSaati:HH\\:mm}-{m.BitisSaati:HH\\:mm}"));
            return $"{HekimAdi(hekim)} bu saat aralığında müsait değil ({araliklar}). Hizmet süresi: {hizmet.SureDakika} dk.";
        }

        // Çakışma: iki aralık [a,b) ve [c,d) şu durumda çakışır: a < d ve c < b
        var cakisan = await _db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == hekim.Id
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                        && r.BaslangicZamani < bitis && r.BitisZamani > baslangic)
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .FirstOrDefaultAsync();
        if (cakisan != null)
            return $"{HekimAdi(hekim)} {cakisan.BaslangicZamani:HH\\:mm}-{cakisan.BitisZamani:HH\\:mm} arasında başka bir randevudadır. " +
                   $"Seçtiğiniz saat ({basSaat:HH\\:mm}-{bitSaat:HH\\:mm}, {hizmet.SureDakika} dk) bununla çakışıyor.";

        var hayvanCakismasi = await _db.Randevular.AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId
                           && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                           && r.BaslangicZamani < bitis && r.BitisZamani > baslangic);
        if (hayvanCakismasi)
            return "Evcil hayvanınızın bu saat aralığında başka bir randevusu var.";

        return null;
    }

    public async Task<IslemSonucu<Randevu>> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (!adminMi && !await HekiminRandevusuMuAsync(randevu, kullaniciId))
            return IslemSonucu<Randevu>.Hata("Bu randevu üzerinde yetkiniz yok.");

        var gecerli = (randevu.Durum, yeniDurum) switch
        {
            (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi) => true,
            (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => true,
            _ => false
        };
        if (!gecerli)
            return IslemSonucu<Randevu>.Hata($"'{randevu.Durum}' durumundaki randevu '{yeniDurum}' yapılamaz.");

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Ok(randevu, "Randevu durumu güncellendi.");
    }

    public async Task<IslemSonucu<Randevu>> IptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu == null) return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (!AktifMi(randevu.Durum))
            return IslemSonucu<Randevu>.Hata("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Başlamış veya geçmiş randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Ok(randevu, "Randevu iptal edildi.");
    }

    public async Task<IslemSonucu<MuayeneNotu>> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi,
        string teshis, string? tedavi, string? notlar)
    {
        var randevu = await _db.Randevular.Include(r => r.MuayeneNotu).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu<MuayeneNotu>.Hata("Randevu bulunamadı.");

        if (!adminMi && !await HekiminRandevusuMuAsync(randevu, kullaniciId))
            return IslemSonucu<MuayeneNotu>.Hata("Bu randevu üzerinde yetkiniz yok.");

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu<MuayeneNotu>.Hata("Muayene notu sadece onaylanmış veya tamamlanmış randevuya girilebilir.");

        var not = randevu.MuayeneNotu ?? new MuayeneNotu { RandevuId = randevu.Id };
        not.Teshis = teshis;
        not.Tedavi = tedavi;
        not.Notlar = notlar;
        not.Tarih = DateTime.Now;
        if (randevu.MuayeneNotu == null) _db.MuayeneNotlari.Add(not);

        // Not girilen randevu tamamlanmış sayılır.
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu<MuayeneNotu>.Ok(not, "Muayene notu kaydedildi, randevu tamamlandı.");
    }

    private async Task<bool> HekiminRandevusuMuAsync(Randevu randevu, string kullaniciId)
    {
        var hekimId = await _db.Veterinerler
            .Where(v => v.KullaniciId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
        return hekimId.HasValue && hekimId.Value == randevu.VeterinerId;
    }

    private static bool HaftaSonuMu(DayOfWeek gun) => gun == DayOfWeek.Saturday || gun == DayOfWeek.Sunday;
    private static TimeOnly Max(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Min(TimeOnly a, TimeOnly b) => a < b ? a : b;
    private static string HekimAdi(Veteriner v) => string.IsNullOrWhiteSpace(v.Unvan) ? v.AdSoyad : $"{v.Unvan} {v.AdSoyad}";
}
