using VeterinerKlinik.Models;

namespace VeterinerKlinik.Helpers;

// View'larda tekrar eden küçük biçimlendirme işleri (Türkçe gün adı, durum rozeti, para biçimi).
public static class Gorunum
{
    private static readonly string[] GunAdlari = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

    public static string GunAdi(DayOfWeek gun) => GunAdlari[(int)gun];

    // Pazartesi ile başlayan hafta sırası
    public static IEnumerable<DayOfWeek> HaftaGunleri() => new[]
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string DurumAdi(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => d.ToString()
    };

    public static string DurumRenk(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "warning text-dark",
        RandevuDurumu.Onaylandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.IptalEdildi => "secondary",
        RandevuDurumu.Tamamlandi => "primary",
        _ => "light"
    };

    public static string Para(decimal tutar) => tutar.ToString("N2", new System.Globalization.CultureInfo("tr-TR")) + " ₺";

    public static string Tarih(DateTime t) => t.ToString("dd.MM.yyyy HH:mm");
    public static string Tarih(DateOnly t) => t.ToString("dd.MM.yyyy");

    public static string Yas(DateOnly dogum)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month - (bugun.Day < dogum.Day ? 1 : 0);
        if (ay < 1) return "1 aydan küçük";
        return ay < 12 ? $"{ay} aylık" : $"{ay / 12} yaşında";
    }
}
