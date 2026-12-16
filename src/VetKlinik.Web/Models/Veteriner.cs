using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

/// <summary>Klinikte çalışan veteriner hekim.</summary>
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Uzmanlik { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    public string? Telefon { get; set; }

    /// <summary>Veterinerin giriş yaptığı kullanıcı hesabı (isteğe bağlı).</summary>
    public string? UserId { get; set; }
    public AppUser? User { get; set; }

    public List<VeterinerHizmet> Hizmetler { get; set; } = new();
    public List<Musaitlik> Musaitlikler { get; set; } = new();
}

/// <summary>Veteriner ile verebildiği hizmetler arasındaki çoka-çok ilişki.</summary>
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}
