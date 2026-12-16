using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Klinik bilgileri ve çalışma saatleri (uygulamada tek klinik vardır).</summary>
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);
}
