using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>
/// Evcil hayvan işlemleri. Her sorgu sahibin Id'si ile filtrelenir; böylece bir üye
/// adres çubuğunda id değiştirerek başka bir üyenin hayvanına ulaşamaz.
/// </summary>
public class EvcilHayvanService
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly AppDbContext _db;

    public EvcilHayvanService(AppDbContext db) => _db = db;

    public IQueryable<EvcilHayvan> Listele(string sahipId) =>
        _db.EvcilHayvanlar.Where(e => e.SahipId == sahipId).OrderBy(e => e.Ad);

    public IQueryable<EvcilHayvan> Tumu() => _db.EvcilHayvanlar.Include(e => e.Sahip).OrderBy(e => e.Ad);

    /// <summary>Hayvanı getirir; kullanıcı sahibi değilse (ve Admin/Veteriner değilse) null döner.</summary>
    public Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId, bool tumunuGorebilir) =>
        _db.EvcilHayvanlar
            .Include(e => e.Sahip)
            .Include(e => e.Asilar)
            .FirstOrDefaultAsync(e => e.Id == id && (tumunuGorebilir || e.SahipId == kullaniciId));

    /// <summary>MCP araçları için: sahibin hayvanını adına göre bulur (büyük/küçük harf duyarsız).</summary>
    public async Task<EvcilHayvan?> AdIleGetirAsync(string ad, string sahipId)
    {
        var aranan = ad.Trim().ToLower(Tr);
        var liste = await Listele(sahipId).ToListAsync();
        return liste.FirstOrDefault(e => e.Ad.ToLower(Tr) == aranan);
    }

    public async Task EkleAsync(EvcilHayvan hayvan, string sahipId)
    {
        hayvan.SahipId = sahipId;
        // Güvenlik: formdan bağlanmış olabilecek iç içe kayıtlar (randevu, aşı) kaydedilmez.
        hayvan.Randevular.Clear();
        hayvan.Asilar.Clear();
        hayvan.Sahip = null;
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
    }

    /// <summary>Yalnızca sahibi güncelleyebilir. Başarılıysa true.</summary>
    public async Task<bool> GuncelleAsync(EvcilHayvan form, string sahipId)
    {
        var h = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == form.Id && e.SahipId == sahipId);
        if (h == null) return false;
        h.Ad = form.Ad;
        h.Tur = form.Tur;
        h.Irk = form.Irk;
        h.DogumTarihi = form.DogumTarihi;
        h.Kilo = form.Kilo;
        if (form.FotografYolu != null) h.FotografYolu = form.FotografYolu;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Yalnızca sahibi silebilir. Onaylanmış veya tamamlanmış randevusu (muayene geçmişi) olan hayvan
    /// silinemez; bekleyen/reddedilen/iptal randevuları hayvanla birlikte silinir.
    /// </summary>
    public async Task<Sonuc<bool>> SilAsync(int id, string sahipId)
    {
        var h = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == id && e.SahipId == sahipId);
        if (h == null) return Sonuc.Fail<bool>("Evcil hayvan bulunamadı.");
        var randevular = await _db.Randevular.Where(r => r.EvcilHayvanId == id).ToListAsync();
        if (randevular.Any(r => r.Durum is RandevuDurum.Onaylandi or RandevuDurum.Tamamlandi))
            return Sonuc.Fail<bool>("Onaylanmış veya tamamlanmış randevusu olan hayvan silinemez (muayene geçmişi korunur).");
        _db.Randevular.RemoveRange(randevular);
        _db.EvcilHayvanlar.Remove(h);
        await _db.SaveChangesAsync();
        return Sonuc.Ok(true);
    }
}
