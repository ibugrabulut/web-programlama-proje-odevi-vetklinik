using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Veterinerin haftanın bir gününde randevu kabul ettiği saat aralığı.</summary>
public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
            yield return new ValidationResult("Bitiş saati başlangıçtan sonra olmalıdır.", new[] { nameof(Bitis) });
    }
}
