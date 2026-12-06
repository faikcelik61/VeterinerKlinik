using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Hekimin haftanın belirli bir gününde çalıştığı saat aralığı.
// Örn: Pazartesi 09:00 - 13:00. Bir hekimin aynı güne birden fazla aralığı olabilir.
public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
