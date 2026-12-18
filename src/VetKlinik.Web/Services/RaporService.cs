using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public record HizmetCiro(int HizmetId, string Hizmet, int RandevuSayisi, decimal Ciro);

/// <summary>LINQ ile raporlama sorguları.</summary>
public class RaporService
{
    private readonly AppDbContext _db;
    public RaporService(AppDbContext db) => _db = db;

    /// <summary>Hizmet türüne göre randevu sayısı ve ciro. Yalnızca onaylanan ve tamamlanan randevular sayılır.</summary>
    public async Task<List<HizmetCiro>> HizmetCiroAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular
            .Where(r => r.Durum == RandevuDurum.Onaylandi || r.Durum == RandevuDurum.Tamamlandi);

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis.HasValue)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        // SQLite decimal toplamayı desteklemediği için satırlar çekilip gruplama bellekte yapılır.
        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAd = r.Hizmet!.Ad, r.Ucret })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAd })
            .Select(g => new HizmetCiro(g.Key.HizmetId, g.Key.HizmetAd, g.Count(), g.Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro)
            .ToList();
    }
}
