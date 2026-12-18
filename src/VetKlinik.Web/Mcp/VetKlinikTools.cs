using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

/// <summary>
/// Yapay zekâ asistanının çağırabileceği MCP araçları. İş kuralları burada değil, MVC ve REST API'nin
/// de kullandığı servis katmanındadır. Araçlar yalnızca anahtarın sahibi olan kullanıcının verisini döndürür.
/// </summary>
[McpServerToolType]
public class VetKlinikTools
{
    private readonly RandevuService _randevular;
    private readonly EvcilHayvanService _hayvanlar;
    private readonly AsiService _asilar;
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public VetKlinikTools(RandevuService randevular, EvcilHayvanService hayvanlar, AsiService asilar, AppDbContext db, IHttpContextAccessor http)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _asilar = asilar;
        _db = db;
        _http = http;
    }

    private string KullaniciId => _http.HttpContext!.User.Id();

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler. Ayrıca randevu alınabilecek hizmetleri ve Id'lerini verir.")]
    public async Task<string> Hayvanlarim()
    {
        var hayvanlar = await _hayvanlar.Listele(KullaniciId).ToListAsync();
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine(hayvanlar.Count == 0 ? "Kayıtlı evcil hayvanınız yok." : "Evcil hayvanlarınız:");
        foreach (var h in hayvanlar)
            sb.AppendLine($"- {h.Ad}: {h.Tur}, {h.Irk}, {h.Kilo.ToString(Bicim.Tr)} kg, doğum {Bicim.Tarih(h.DogumTarihi)}");
        sb.AppendLine().AppendLine("Hizmetler (hizmetId: ad, süre, ücret):");
        foreach (var h in hizmetler)
            sb.AppendLine($"- {h.Id}: {h.Ad}, {h.SureDakika} dk, {Bicim.Para(h.Ucret)}");
        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen gün ve hizmet için boş olan veteriner hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin Id'si (hayvanlarim aracı hizmet listesini verir)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-16)")] string tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return "Hizmet bulunamadı.";
        if (!TarihCoz(tarih, out var gun)) return "Tarih anlaşılamadı. yyyy-MM-dd biçiminde girin.";

        var slotlar = await _randevular.UygunSaatlerAsync(hizmetId, DateOnly.FromDateTime(gun));
        if (slotlar.Count == 0) return $"{Bicim.Tarih(DateOnly.FromDateTime(gun))} günü {hizmet.Ad} için uygun saat yok.";

        var sb = new StringBuilder($"{Bicim.Tarih(DateOnly.FromDateTime(gun))} — {hizmet.Ad} ({hizmet.SureDakika} dk, {Bicim.Para(hizmet.Ucret)}) için uygun saatler:\n");
        foreach (var g in slotlar.GroupBy(s => new { s.VeterinerId, s.VeterinerAd }))
            sb.AppendLine($"- {g.Key.VeterinerAd} (veterinerId: {g.Key.VeterinerId}): {string.Join(", ", g.Select(s => s.Baslangic.ToString("HH:mm")))}");
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Evcil hayvanın geçmiş aşılarını, yaklaşan ve tarihi geçmiş aşı dozlarını döner. Örnek: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var hayvan = await _hayvanlar.AdIleGetirAsync(hayvanAdi, KullaniciId);
        if (hayvan == null) return $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";

        var t = await _asilar.TakvimAsync(hayvan.Id);
        var sb = new StringBuilder($"{t.HayvanAdi} için aşı takvimi\n");
        sb.AppendLine("Yaklaşan dozlar:");
        if (t.Yaklasan.Count == 0) sb.AppendLine("- Yok");
        foreach (var a in t.Yaklasan) sb.AppendLine($"- {a.AsiAdi}: {Bicim.Tarih(a.SonrakiDozTarihi)}");
        if (t.Geciken.Count > 0)
        {
            sb.AppendLine("Tarihi geçmiş dozlar:");
            foreach (var a in t.Geciken) sb.AppendLine($"- {a.AsiAdi}: {Bicim.Tarih(a.SonrakiDozTarihi)}");
        }
        sb.AppendLine("Geçmiş aşılar:");
        foreach (var a in t.Gecmis) sb.AppendLine($"- {a.AsiAdi}: {Bicim.Tarih(a.YapildigiTarih)}");
        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu talebi oluşturur. Saat uygun değilse nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmetin Id'si")] int hizmetId,
        [Description("Veteriner Id'si (uygun_saatler aracı verir)")] int veterinerId,
        [Description("Randevu tarihi ve saati, 'yyyy-MM-dd HH:mm' biçiminde (ör. 2026-12-16 10:30)")] string tarihSaat)
    {
        var hayvan = await _hayvanlar.AdIleGetirAsync(hayvanAdi, KullaniciId);
        if (hayvan == null) return $"Randevu oluşturulamadı: '{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";
        if (!TarihCoz(tarihSaat, out var baslangic)) return "Randevu oluşturulamadı: tarih/saat anlaşılamadı. 'yyyy-MM-dd HH:mm' biçiminde girin.";

        var sonuc = await _randevular.OlusturAsync(KullaniciId, hayvan.Id, hizmetId, veterinerId, baslangic);
        if (!sonuc.Basarili) return "Randevu oluşturulamadı: " + sonuc.Hata;

        var r = await _randevular.Tumu().Include(x => x.Hizmet).Include(x => x.Veteriner).FirstAsync(x => x.Id == sonuc.Deger!.Id);
        return $"Randevu talebi oluşturuldu (#{r.Id}). Durum: Bekliyor (klinik onayı bekleniyor).\n" +
               $"{hayvan.Ad} · {r.Hizmet!.Ad} · {r.Veteriner!.AdSoyad} · {Bicim.TarihSaat(r.Baslangic)}-{r.Bitis:HH:mm} · {Bicim.Para(r.Ucret)}";
    }

    private static bool TarihCoz(string metin, out DateTime sonuc) =>
        DateTime.TryParse(metin, CultureInfo.InvariantCulture, DateTimeStyles.None, out sonuc)
        || DateTime.TryParse(metin, Bicim.Tr, DateTimeStyles.None, out sonuc);
}
