using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.ViewModels;

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500)]
    [Display(Name = "Notunuz (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    public List<SelectListItem> HayvanSecenekleri { get; set; } = new();
    public List<SelectListItem> HizmetSecenekleri { get; set; } = new();
    public List<SelectListItem> VeterinerSecenekleri { get; set; } = new();
}

public class MuayeneNotuViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Teşhis")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Tedavi / Reçete")]
    public string? Tedavi { get; set; }

    [StringLength(1000)]
    [Display(Name = "Ek Notlar")]
    public string? Notlar { get; set; }

    // Formun üstünde gösterilecek bilgi
    public string? RandevuOzeti { get; set; }
}
