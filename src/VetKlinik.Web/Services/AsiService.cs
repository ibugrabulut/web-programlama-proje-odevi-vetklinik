using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>Bir hayvanın aşı geçmişi, yaklaşan ve tarihi geçmiş (geciken) dozları.</summary>
public record AsiTakvimi(int HayvanId, string HayvanAdi, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan, List<AsiKaydi> Geciken);

/// <summary>Aşı kayıtları. Yetki kontrolü (hayvan kime ait) çağıran tarafta EvcilHayvanService ile yapılır.</summary>
public class AsiService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public AsiService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    public async Task<AsiTakvimi> TakvimAsync(int hayvanId)
    {
        var bugun = DateOnly.FromDateTime(_zaman.GetLocalNow().DateTime);
        var hayvan = await _db.EvcilHayvanlar.FirstAsync(e => e.Id == hayvanId);
        var kayitlar = await _db.AsiKayitlari.Where(a => a.EvcilHayvanId == hayvanId).ToListAsync();

        return new AsiTakvimi(
            hayvan.Id,
            hayvan.Ad,
            Gecmis: kayitlar.OrderByDescending(a => a.YapildigiTarih).ToList(),
            Yaklasan: kayitlar.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).ToList(),
            Geciken: kayitlar.Where(a => a.SonrakiDozTarihi < bugun).OrderBy(a => a.SonrakiDozTarihi).ToList());
    }

    public Task<AsiKaydi?> GetirAsync(int id) =>
        _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);

    public async Task EkleAsync(AsiKaydi kayit)
    {
        // Güvenlik: formdan bağlanmış olabilecek iç içe hayvan nesnesi kaydedilmez; yalnızca Id kullanılır.
        kayit.EvcilHayvan = null;
        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
    }

    public async Task GuncelleAsync(AsiKaydi mevcut, AsiKaydi form)
    {
        mevcut.AsiAdi = form.AsiAdi;
        mevcut.YapildigiTarih = form.YapildigiTarih;
        mevcut.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
    }

    public async Task SilAsync(AsiKaydi kayit)
    {
        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
    }
}
