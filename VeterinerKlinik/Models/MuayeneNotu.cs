using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Tamamlanan her randevu için hekimin girdiği not (randevu ile bire-bir).
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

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

    [Display(Name = "Tarih")]
    public DateTime Tarih { get; set; } = DateTime.Now;
}
