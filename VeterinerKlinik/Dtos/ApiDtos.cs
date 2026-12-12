namespace VeterinerKlinik.Dtos;

// DTO (Data Transfer Object): API dışarıya entity'nin kendisini değil, sadece gereken alanları döndürür.
// Böylece şifre hash'i, sahip kimliği gibi alanlar sızmaz ve döngüsel ilişki (JSON cycle) sorunu olmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string? Unvan, List<string> Uzmanliklar, List<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string VeterinerAdi, int BosSaatSayisi, List<string> Saatler);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, double Kilo);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan, List<AsiDto> Geciken);

public record RandevuDto(
    int Id,
    string EvcilHayvan,
    string Hizmet,
    string Veteriner,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    string Durum);

// POST api/randevular gövdesi
public class RandevuOlusturDto
{
    [System.ComponentModel.DataAnnotations.Required]
    public int? EvcilHayvanId { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    public int? HizmetId { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    public int? VeterinerId { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    public DateTime? Baslangic { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Not { get; set; }
}

public record HizmetRaporDto(int HizmetId, string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record RaporOzetDto(DateOnly? Baslangic, DateOnly? Bitis, int ToplamRandevu, decimal ToplamCiro, List<HizmetRaporDto> Hizmetler);

public record HataDto(string Mesaj);
