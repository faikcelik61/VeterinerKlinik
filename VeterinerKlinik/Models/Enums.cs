using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Randevunun yaşam döngüsü:
// Bekliyor -> (Admin/Veteriner) Onaylandi veya Reddedildi
// Onaylandi -> Tamamlandi (muayene notu girilir)
// Bekliyor/Onaylandi -> IptalEdildi (hayvan sahibi iptal eder)
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "İptal Edildi")] IptalEdildi = 3,
    [Display(Name = "Tamamlandı")] Tamamlandi = 4
}

// Rol adlarını tek yerde tutuyoruz; [Authorize(Roles = Roller.Admin)] gibi kullanılır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
