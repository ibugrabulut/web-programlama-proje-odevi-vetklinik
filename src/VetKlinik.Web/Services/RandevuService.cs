using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>Bir veterinerin belirli bir saatte boş olduğu randevu aralığı.</summary>
public record UygunSlot(int VeterinerId, string VeterinerAd, DateTime Baslangic);

/// <summary>
/// Randevu iş kuralları tek yerde: müsaitlik, çakışma kontrolü, oluşturma, onay/red, muayene notu.
/// MVC sayfaları, REST API ve MCP araçları bu servisi kullanır.
/// </summary>
public class RandevuService
{
    public const int SlotAraligiDakika = 15;

    // Reddedilen ve iptal edilen randevular saati meşgul etmez.
    private static readonly RandevuDurum[] AktifDurumlar = { RandevuDurum.Bekliyor, RandevuDurum.Onaylandi, RandevuDurum.Tamamlandi };

    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public RandevuService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    /// <summary>Seçilen gün ve hizmet için tüm uygun veteriner/saat kombinasyonlarını döner.</summary>
    public async Task<List<UygunSlot>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return new List<UygunSlot>();

        var gun = tarih.DayOfWeek;
        var veterinerler = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var sonuc = new List<UygunSlot>();

        foreach (var vet in veterinerler)
        {
            var randevular = await GunlukRandevularAsync(vet.Id, gunBasi, null);
            foreach (var m in vet.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                for (var bas = gunBasi + m.Baslangic.ToTimeSpan();
                     bas.AddMinutes(hizmet.SureDakika) <= gunBasi + m.Bitis.ToTimeSpan();
                     bas = bas.AddMinutes(SlotAraligiDakika))
                {
                    var bit = bas.AddMinutes(hizmet.SureDakika);
                    if (bas <= Simdi) continue;
                    if (klinik != null && !KlinikSaatineUygun(klinik, bas, bit)) continue;
                    if (randevular.Any(r => Cakisir(r, bas, bit))) continue;
                    sonuc.Add(new UygunSlot(vet.Id, vet.AdSoyad, bas));
                }
            }
        }
        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAd).ToList();
    }

    /// <summary>Randevu alınabilirse null, alınamazsa nedenini döner.</summary>
    public async Task<string?> UygunlukHatasiAsync(int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return "Hizmet bulunamadı.";
        var vet = await _db.Veterinerler.Include(v => v.Hizmetler).Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet == null) return "Veteriner bulunamadı.";

        if (baslangic.Second != 0 || baslangic.Millisecond != 0 || baslangic.Minute % SlotAraligiDakika != 0)
            return "Randevu saati 15 dakikalık aralıklarla seçilmelidir (ör. 10:00, 10:15).";
        if (baslangic <= Simdi) return "Bu tarih geçmişte kalıyor.";
        if (vet.Hizmetler.All(h => h.HizmetId != hizmetId)) return "Veteriner bu hizmeti vermiyor.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        // Randevu gece yarısını geçemez ve tamamen bir müsaitlik aralığının içinde olmalıdır.
        var musait = bitis.Date == baslangic.Date || bitis == baslangic.Date.AddDays(1)
            ? vet.Musaitlikler.Any(m => m.Gun == baslangic.DayOfWeek
                                        && m.Baslangic <= basSaat
                                        && baslangic.Date + m.Bitis.ToTimeSpan() >= bitis)
            : false;
        if (!musait) return "Veteriner bu saatte müsait değil.";

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik != null && !KlinikSaatineUygun(klinik, baslangic, bitis))
            return $"Klinik {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet vermektedir.";

        var randevular = await GunlukRandevularAsync(veterinerId, baslangic.Date, haricRandevuId);
        var cakisan = randevular.FirstOrDefault(r => Cakisir(r, baslangic, bitis));
        if (cakisan != null)
            return $"Seçilen saat başka bir randevuyla çakışıyor ({cakisan.Baslangic:HH:mm}-{cakisan.Bitis:HH:mm}).";

        return null;
    }

    /// <summary>Hayvan sahibi için "Bekliyor" durumunda yeni randevu oluşturur.</summary>
    public async Task<Sonuc<Randevu>> OlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        baslangic = YerelSaat(baslangic);

        // Sahiplik kontrolü: başka birinin hayvanı "bulunamadı" sayılır.
        var hayvanVar = await _db.EvcilHayvanlar.AnyAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
        if (!hayvanVar) return Sonuc.Fail<Randevu>("Evcil hayvan bulunamadı.");

        var hata = await UygunlukHatasiAsync(veterinerId, hizmetId, baslangic);
        if (hata != null) return Sonuc.Fail<Randevu>(hata);

        var hizmet = (await _db.Hizmetler.FindAsync(hizmetId))!;
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurum.Bekliyor,
            OlusturmaTarihi = Simdi
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return Sonuc.Ok(randevu);
    }

    /// <summary>Onay, red veya tamamlama. Veteriner yalnızca kendi randevusunu değiştirebilir; Admin hepsini.</summary>
    public async Task<Sonuc<Randevu>> DurumDegistirAsync(int randevuId, RandevuDurum yeni, string kullaniciId, bool admin)
    {
        var r = await YetkiliRandevuAsync(randevuId, kullaniciId, admin);
        if (r == null) return Sonuc.Fail<Randevu>("Bu işlem için yetkiniz yok.");

        var gecerli = yeni switch
        {
            RandevuDurum.Onaylandi or RandevuDurum.Reddedildi => r.Durum == RandevuDurum.Bekliyor,
            RandevuDurum.Tamamlandi => r.Durum == RandevuDurum.Onaylandi,
            _ => false
        };
        if (!gecerli) return Sonuc.Fail<Randevu>($"'{r.Durum}' durumundaki randevu '{yeni}' yapılamaz.");

        if (yeni == RandevuDurum.Onaylandi)
        {
            // Onay anında da çakışma kontrolü (ör. admin elle saat değiştirmişse).
            var hata = await UygunlukCakismaHatasiAsync(r);
            if (hata != null) return Sonuc.Fail<Randevu>(hata);
        }

        r.Durum = yeni;
        await _db.SaveChangesAsync();
        return Sonuc.Ok(r);
    }

    /// <summary>Tamamlanan randevuya veterinerin muayene notunu yazar.</summary>
    public async Task<Sonuc<Randevu>> NotGirAsync(int randevuId, string not, string kullaniciId, bool admin)
    {
        var r = await YetkiliRandevuAsync(randevuId, kullaniciId, admin);
        if (r == null) return Sonuc.Fail<Randevu>("Bu işlem için yetkiniz yok.");
        if (r.Durum != RandevuDurum.Tamamlandi) return Sonuc.Fail<Randevu>("Muayene notu yalnızca tamamlanan randevulara girilebilir.");
        if (string.IsNullOrWhiteSpace(not)) return Sonuc.Fail<Randevu>("Muayene notu boş olamaz.");

        r.MuayeneNotu = not.Trim();
        await _db.SaveChangesAsync();
        return Sonuc.Ok(r);
    }

    /// <summary>Hayvan sahibinin kendi bekleyen/onaylı randevusunu iptal etmesi.</summary>
    public async Task<Sonuc<Randevu>> IptalAsync(int randevuId, string sahipId)
    {
        var r = await SahibinRandevulari(sahipId).FirstOrDefaultAsync(x => x.Id == randevuId);
        if (r == null) return Sonuc.Fail<Randevu>("Randevu bulunamadı.");
        if (r.Durum is not (RandevuDurum.Bekliyor or RandevuDurum.Onaylandi))
            return Sonuc.Fail<Randevu>("Bu randevu iptal edilemez.");
        r.Durum = RandevuDurum.Iptal;
        await _db.SaveChangesAsync();
        return Sonuc.Ok(r);
    }

    public IQueryable<Randevu> SahibinRandevulari(string sahipId) =>
        _db.Randevular.Where(r => r.EvcilHayvan!.SahipId == sahipId);

    public IQueryable<Randevu> VeterinerinRandevulari(string userId) =>
        _db.Randevular.Where(r => r.Veteriner!.UserId == userId);

    public IQueryable<Randevu> Tumu() => _db.Randevular;

    // ---- yardımcılar ----

    /// <summary>API'den "Z" veya saat dilimiyle gelen zamanı kliniğin yerel saatine çevirir.</summary>
    private DateTime YerelSaat(DateTime t) => t.Kind switch
    {
        DateTimeKind.Utc => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(t, _zaman.LocalTimeZone), DateTimeKind.Unspecified),
        DateTimeKind.Local => DateTime.SpecifyKind(t, DateTimeKind.Unspecified),
        _ => t
    };

    private async Task<Randevu?> YetkiliRandevuAsync(int randevuId, string kullaniciId, bool admin) =>
        await (admin ? _db.Randevular : VeterinerinRandevulari(kullaniciId))
            .FirstOrDefaultAsync(r => r.Id == randevuId);

    private async Task<string?> UygunlukCakismaHatasiAsync(Randevu r)
    {
        var randevular = await GunlukRandevularAsync(r.VeterinerId, r.Baslangic.Date, r.Id);
        var cakisan = randevular.FirstOrDefault(x => Cakisir(x, r.Baslangic, r.Bitis));
        return cakisan == null ? null
            : $"Seçilen saat başka bir randevuyla çakışıyor ({cakisan.Baslangic:HH:mm}-{cakisan.Bitis:HH:mm}).";
    }

    private Task<List<Randevu>> GunlukRandevularAsync(int veterinerId, DateTime gun, int? haricId)
    {
        var ertesiGun = gun.AddDays(1);
        return _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && r.Baslangic >= gun && r.Baslangic < ertesiGun
                        && AktifDurumlar.Contains(r.Durum)
                        && r.Id != haricId)
            .ToListAsync();
    }

    /// <summary>İki zaman aralığı [bas, bit) kesişiyor mu? Hizmet süresi bitiş hesabına dahildir.</summary>
    private static bool Cakisir(Randevu r, DateTime bas, DateTime bit) => r.Baslangic < bit && bas < r.Bitis;

    private static bool KlinikSaatineUygun(Klinik k, DateTime bas, DateTime bit) =>
        TimeOnly.FromDateTime(bas) >= k.AcilisSaati && bit <= bas.Date + k.KapanisSaati.ToTimeSpan();
}
