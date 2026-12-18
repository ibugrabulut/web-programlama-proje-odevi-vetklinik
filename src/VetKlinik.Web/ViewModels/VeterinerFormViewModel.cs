using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.ViewModels;

/// <summary>Veteriner ekleme/düzenleme formu: hekim bilgileri, verdiği hizmetler ve (isteğe bağlı) giriş hesabı.</summary>
public class VeterinerFormViewModel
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

    [Display(Name = "Verdiği Hizmetler")]
    public List<int> HizmetIdler { get; set; } = new();

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş e-postası")]
    public string? Email { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    public bool HesabiVar { get; set; }
    public List<Hizmet> TumHizmetler { get; set; } = new();
}
