using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    // Hekimin giriş yaptığı Identity kullanıcısı (rolü "Veteriner")
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    // Çoka-çok ilişkiler: EF Core ara tabloları kendisi oluşturur.
    public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Bire-çok: hekimin haftalık müsaitlik aralıkları
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
