using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class RandevuOlusturViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }
}
