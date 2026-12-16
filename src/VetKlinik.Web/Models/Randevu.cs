using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Web.Models;

public enum RandevuDurum
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi,
    Iptal
}

/// <summary>Bir evcil hayvan için alınan randevu. Süre ve ücret, alındığı andaki hizmetten kopyalanır.</summary>
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Tarih / Saat")]
    public DateTime Baslangic { get; set; }

    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurum Durum { get; set; } = RandevuDurum.Bekliyor;

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; }

    /// <summary>Randevunun bitiş zamanı (veritabanında tutulmaz, hesaplanır).</summary>
    [NotMapped]
    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}
