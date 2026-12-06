using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Uygulama tek klinik üzerinde çalışır (ödevde kabul ediliyor).
// Kliniğin çalışma saatleri randevu uygunluk hesabında kullanılır.
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    [Display(Name = "Hafta Sonu Açık mı?")]
    public bool HaftaSonuAcik { get; set; }
}
