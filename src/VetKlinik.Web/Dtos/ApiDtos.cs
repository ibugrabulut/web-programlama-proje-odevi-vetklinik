using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Dtos;

// REST API, veritabanı entity'leri yerine bu DTO'ları döndürür (gereksiz/gizli alanlar dışarı çıkmaz).

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, List<string> Hizmetler);

public record UygunHekimDto(int Id, string AdSoyad, string Uzmanlik, int BosSaatSayisi, string IlkBosSaat);

public record UygunSlotDto(int VeterinerId, string VeterinerAd, DateTime Baslangic);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan, List<AsiDto> Geciken);

public record RandevuDto(int Id, string EvcilHayvan, string Hizmet, string Veteriner, DateTime Baslangic, DateTime Bitis,
    int SureDakika, decimal Ucret, string Durum, string? MuayeneNotu);

public record HizmetCiroDto(int HizmetId, string Hizmet, int RandevuSayisi, decimal Ciro);

public record HataDto(string Hata);

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue)] public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue)] public int HizmetId { get; set; }
    [Range(1, int.MaxValue)] public int VeterinerId { get; set; }
    [Required] public DateTime? Baslangic { get; set; }
}
