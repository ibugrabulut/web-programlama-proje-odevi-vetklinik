using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Hayvan sahibine ait evcil hayvan.</summary>
public class EvcilHayvan
{
    public int Id { get; set; }

    /// <summary>Sahibin kullanıcı Id'si. Yetki kontrolleri bu alanla yapılır.</summary>
    public string SahipId { get; set; } = "";
    public AppUser? Sahip { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50)]
    public string Irk { get; set; } = "";

    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public List<AsiKaydi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
