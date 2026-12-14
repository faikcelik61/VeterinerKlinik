using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// MCP (Model Context Protocol) araçları.
// Bir yapay zekâ asistanı (Claude Desktop, VS Code, MCP Inspector) bu metotları "araç" olarak çağırır.
// ÖNEMLİ: Araçlar iş kurallarını kendisi yazmaz; MVC ve REST API'nin kullandığı
// IRandevuService ve IAsiService'i çağırır (iş kuralları tek yerde).
// Kullanıcı kimliği, McpTokenAuthHandler'ın doğruladığı token'dan gelir.
[McpServerToolType]
public class KlinikMcpAraclari
{
    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Türkçe karakterler okunur kalsın
    };

    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;
    private readonly IAsiService _asiService;
    private readonly IHttpContextAccessor _http;

    public KlinikMcpAraclari(AppDbContext db, IRandevuService randevuService, IAsiService asiService, IHttpContextAccessor http)
    {
        _db = db;
        _randevuService = randevuService;
        _asiService = asiService;
        _http = http;
    }

    private ClaimsPrincipal? Kullanici => _http.HttpContext?.User;
    private string? KullaniciId => Kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool UyeMi => Kullanici?.IsInRole(Roller.Uye) == true;

    private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyar);

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri id, süre (dakika) ve ücret (TL) bilgileriyle listeler. Randevu almadan önce hizmetId bulmak için kullanılır.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return Json(hizmetler.Select(h => new { h.Id, h.Ad, h.SureDakika, Ucret = h.Ucret, h.Aciklama }));
    }

    [McpServerTool(Name = "evcil_hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler.")]
    public async Task<string> EvcilHayvanlarim()
    {
        if (!UyeMi) return "Bu araç sadece hayvan sahibi (Üye) hesaplarıyla kullanılabilir.";

        var kullaniciId = KullaniciId;
        var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Id, e.Ad, e.Tur, e.Irk, DogumTarihi = e.DogumTarihi.ToString("yyyy-MM-dd"), e.Kilo })
            .ToListAsync();

        return hayvanlar.Count == 0 ? "Kayıtlı evcil hayvanınız yok." : Json(hayvanlar);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen tarihte, seçilen hizmet için boş olan veteriner hekimleri ve başlangıç saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele ile bulunur)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-10")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örn: 2026-12-10";

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return $"{hizmetId} numaralı hizmet bulunamadı.";

        var liste = await _randevuService.UygunSaatleriGetirAsync(hizmetId, gun);
        var dolu = liste.Where(h => h.Saatler.Count > 0).ToList();
        if (dolu.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde '{hizmet.Ad}' için boş saat yok (klinik kapalı olabilir veya tüm saatler dolu).";

        return Json(new
        {
            Tarih = gun.ToString("yyyy-MM-dd"),
            Hizmet = hizmet.Ad,
            SureDakika = hizmet.SureDakika,
            Hekimler = dolu.Select(h => new
            {
                h.VeterinerId,
                h.VeterinerAdi,
                BosSaatler = h.Saatler.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
            })
        });
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının geçmiş aşılarını, yaklaşan ve gecikmiş aşılarını döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
    {
        if (!UyeMi) return "Bu araç sadece hayvan sahibi (Üye) hesaplarıyla kullanılabilir.";

        var hayvan = await HayvanBulAsync(hayvanAdi);
        if (hayvan.Hata != null) return hayvan.Hata;

        var takvim = await _asiService.AsiTakvimiGetirAsync(hayvan.Id, KullaniciId!);
        if (takvim == null) return "Evcil hayvan bulunamadı.";

        static object Donustur(AsiKaydi a) => new
        {
            a.AsiAdi,
            YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
            SonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd")
        };

        return Json(new
        {
            Hayvan = takvim.HayvanAdi,
            Bugun = DateTime.Today.ToString("yyyy-MM-dd"),
            Yaklasan = takvim.Yaklasan.Select(Donustur),
            Geciken = takvim.Geciken.Select(Donustur),
            Gecmis = takvim.Gecmis.Select(Donustur)
        });
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu talebi oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar. Önce uygun_saatler ile boş saatleri kontrol etmek önerilir.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Veteriner hekim id'si (uygun_saatler sonucundaki VeterinerId)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd")] string tarih,
        [Description("Başlangıç saati, HH:mm. Örn: 14:30")] string saat,
        [Description("İsteğe bağlı not")] string? not = null)
    {
        if (!UyeMi) return "Bu araç sadece hayvan sahibi (Üye) hesaplarıyla kullanılabilir.";

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır.";
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
            return "Saat HH:mm biçiminde olmalıdır. Örn: 14:30";

        var hayvan = await HayvanBulAsync(hayvanAdi);
        if (hayvan.Hata != null) return hayvan.Hata;

        // Kuralların hepsi (müsaitlik, çalışma saati, hizmet süresi dahil çakışma) serviste kontrol edilir.
        var sonuc = await _randevuService.RandevuOlusturAsync(
            KullaniciId!, hayvan.Id, hizmetId, veterinerId, gun.ToDateTime(baslangicSaati), not);

        if (!sonuc.Basarili) return "Randevu oluşturulamadı: " + sonuc.Mesaj;

        var r = sonuc.Veri!;
        return Json(new
        {
            Mesaj = sonuc.Mesaj,
            RandevuId = r.Id,
            Hayvan = r.EvcilHayvan?.Ad,
            Hizmet = r.Hizmet?.Ad,
            Veteriner = r.Veteriner?.AdSoyad,
            Baslangic = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
            Bitis = r.BitisZamani.ToString("yyyy-MM-dd HH:mm"),
            r.SureDakika,
            Ucret = r.Ucret,
            Durum = r.Durum.ToString()
        });
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının yaklaşan randevularını ve durumlarını (Bekliyor, Onaylandi...) listeler.")]
    public async Task<string> Randevularim()
    {
        if (!UyeMi) return "Bu araç sadece hayvan sahibi (Üye) hesaplarıyla kullanılabilir.";

        var kullaniciId = KullaniciId;
        var simdi = DateTime.Now;
        var liste = await _db.Randevular.AsNoTracking()
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId && r.BaslangicZamani >= simdi)
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new
            {
                r.Id,
                Hayvan = r.EvcilHayvan!.Ad,
                Hizmet = r.Hizmet!.Ad,
                Veteriner = r.Veteriner!.AdSoyad,
                r.BaslangicZamani,
                r.Durum
            })
            .ToListAsync();

        if (liste.Count == 0) return "Yaklaşan randevunuz yok.";
        return Json(liste.Select(r => new
        {
            r.Id, r.Hayvan, r.Hizmet, r.Veteriner,
            Baslangic = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
            Durum = r.Durum.ToString()
        }));
    }

    // Hayvanı adından bulur (sadece kullanıcının kendi hayvanları arasında).
    private async Task<(int Id, string? Hata)> HayvanBulAsync(string hayvanAdi)
    {
        var bulunanlar = await _asiService.HayvanlariAdaGoreBulAsync(hayvanAdi, KullaniciId!);
        return bulunanlar.Count switch
        {
            0 => (0, $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı. evcil_hayvanlarim aracıyla listeyi görebilirsiniz."),
            1 => (bulunanlar[0].Id, null),
            _ => (0, $"'{hayvanAdi}' adında birden fazla hayvanınız var; lütfen web arayüzünden kontrol ediniz.")
        };
    }
}
