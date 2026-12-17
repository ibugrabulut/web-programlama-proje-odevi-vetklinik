using System.Globalization;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Helpers;

/// <summary>Ekranda Türkçe biçimlendirme (para, tarih, gün ve durum adları).</summary>
public static class Bicim
{
    public static readonly CultureInfo Tr = new("tr-TR");

    public static string Kilo(decimal kg) => kg.ToString("0.##", Tr) + " kg";
    public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
    public static string Tarih(DateOnly t) => t.ToString("dd.MM.yyyy", Tr);
    public static string Tarih(DateOnly? t) => t.HasValue ? Tarih(t.Value) : "-";
    public static string TarihSaat(DateTime t) => t.ToString("dd.MM.yyyy HH:mm", Tr);
    public static string Saat(TimeOnly t) => t.ToString("HH:mm", Tr);
    public static string Gun(DayOfWeek g) => Tr.DateTimeFormat.GetDayName(g);

    public static string Durum(RandevuDurum d) => d switch
    {
        RandevuDurum.Bekliyor => "Bekliyor",
        RandevuDurum.Onaylandi => "Onaylandı",
        RandevuDurum.Reddedildi => "Reddedildi",
        RandevuDurum.Tamamlandi => "Tamamlandı",
        RandevuDurum.Iptal => "İptal",
        _ => d.ToString()
    };

    public static string DurumRenk(RandevuDurum d) => d switch
    {
        RandevuDurum.Bekliyor => "warning",
        RandevuDurum.Onaylandi => "primary",
        RandevuDurum.Reddedildi => "danger",
        RandevuDurum.Tamamlandi => "success",
        _ => "secondary"
    };
}
