using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Klinikte verilen hizmet (muayene, aşı, kısırlaştırma...).</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public List<VeterinerHizmet> Veterinerler { get; set; } = new();
}
