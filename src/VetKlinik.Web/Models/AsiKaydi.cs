using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Evcil hayvana yapılan aşı ve bir sonraki doz tarihi.</summary>
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi <= YapildigiTarih)
            yield return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.", new[] { nameof(SonrakiDozTarihi) });
    }
}
