using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Bitiş = Başlangıç + hizmet süresi. Çakışma kontrolü bu aralık üzerinden yapılır.
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Randevu anındaki süre ve ücret saklanır; hizmetin fiyatı sonradan değişse de randevu etkilenmez.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }
}
