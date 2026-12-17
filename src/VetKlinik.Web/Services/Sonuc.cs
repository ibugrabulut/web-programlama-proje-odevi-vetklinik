namespace VetKlinik.Web.Services;

/// <summary>Servis işlemlerinin sonucu: başarılıysa değeri, değilse kullanıcıya gösterilecek hata mesajını taşır.</summary>
public record Sonuc<T>(bool Basarili, string? Hata, T? Deger);

public static class Sonuc
{
    public static Sonuc<T> Ok<T>(T deger) => new(true, null, deger);
    public static Sonuc<T> Fail<T>(string hata) => new(false, hata, default);
}
