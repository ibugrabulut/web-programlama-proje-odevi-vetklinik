using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using VetKlinik.Web.Data;
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class McpTests : IClassFixture<TestUygulama>
{
    readonly TestUygulama app;
    public McpTests(TestUygulama app) => this.app = app;

    string AnahtarUret(string email) => app.Kapsam(sp =>
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var userId = db.Users.First(u => u.Email == email).Id;
        return sp.GetRequiredService<McpAnahtarService>().UretAsync(userId).Result;
    });

    async Task<McpClient> Istemci(string anahtar)
    {
        var http = app.Istemci();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/mcp"),
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = "Bearer " + anahtar }
        }, http, null!, ownsHttpClient: true);
        return await McpClient.CreateAsync(transport);
    }

    static string Metin(CallToolResult r) => string.Join("\n", r.Content.OfType<TextContentBlock>().Select(c => c.Text));

    [Fact]
    public async Task Mcp_AnahtarsizIstek_401()
    {
        var c = app.Istemci();
        var res = await c.PostAsync("/mcp", new StringContent("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Mcp_YanlisAnahtar_401()
    {
        var c = app.Istemci();
        c.DefaultRequestHeaders.Add("Authorization", "Bearer vk_yanlis");
        var res = await c.PostAsync("/mcp", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task AnahtarDogrula_DogruVeYanlis_VeYenisiEskisiniGecersizKilar()
    {
        await app.Kapsam(async sp =>
        {
            var s = sp.GetRequiredService<McpAnahtarService>();
            var userId = sp.GetRequiredService<AppDbContext>().Users.First(u => u.Email == "vet2@vetklinik.com").Id;
            var ilk = await s.UretAsync(userId);
            Assert.StartsWith("vk_", ilk);
            Assert.Equal(userId, await s.DogrulaAsync(ilk));
            Assert.Null(await s.DogrulaAsync("vk_baska"));
            var ikinci = await s.UretAsync(userId);
            Assert.Null(await s.DogrulaAsync(ilk));
            Assert.Equal(userId, await s.DogrulaAsync(ikinci));
            // Veritabanında anahtarın kendisi değil, hash'i saklanır.
            Assert.DoesNotContain(sp.GetRequiredService<AppDbContext>().McpAnahtarlari, a => a.AnahtarHash == ikinci);
        });
    }

    [Fact]
    public async Task Araclar_Listelenir()
    {
        await using var c = await Istemci(AnahtarUret("uye@vetklinik.com"));
        var adlar = (await c.ListToolsAsync()).Select(t => t.Name).ToList();
        Assert.Contains("uygun_saatler", adlar);
        Assert.Contains("asi_takvimi", adlar);
        Assert.Contains("randevu_olustur", adlar);
        Assert.Contains("hayvanlarim", adlar);
    }

    [Fact]
    public async Task AsiTakvimi_KendiHayvani_YaklasanDozlariDoner()
    {
        await using var c = await Istemci(AnahtarUret("uye@vetklinik.com"));
        var r = await c.CallToolAsync("asi_takvimi", new Dictionary<string, object?> { ["hayvanAdi"] = "pamuk" });
        var metin = Metin(r);
        Assert.Contains("Pamuk", metin);
        Assert.Contains("Karma Aşı", metin);
        Assert.Contains("Yaklaşan", metin);
    }

    [Fact]
    public async Task AsiTakvimi_BaskasininHayvani_Bulunamadi()
    {
        await using var c = await Istemci(AnahtarUret("vet1@vetklinik.com"));
        var r = await c.CallToolAsync("asi_takvimi", new Dictionary<string, object?> { ["hayvanAdi"] = "Pamuk" });
        Assert.Contains("bulunamadı", Metin(r));
    }

    [Fact]
    public async Task RandevuOlustur_SonraCakisma_NedenDoner()
    {
        await using var c = await Istemci(AnahtarUret("uye@vetklinik.com"));
        var (hizmetId, vetId) = app.Kapsam(sp =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            return (db.Hizmetler.First(h => h.Ad == "Diş Temizliği").Id, db.Veterinerler.First(v => v.AdSoyad == "Dr. Ayşe Yılmaz").Id);
        });
        var gun = DateTime.Today.AddDays(6);
        if (gun.DayOfWeek == DayOfWeek.Sunday) gun = gun.AddDays(1);
        var args = new Dictionary<string, object?>
        {
            ["hayvanAdi"] = "Karabaş", ["hizmetId"] = hizmetId, ["veterinerId"] = vetId,
            ["tarihSaat"] = gun.ToString("yyyy-MM-dd") + " 15:00"
        };

        var ilk = Metin(await c.CallToolAsync("randevu_olustur", args));
        Assert.Contains("Bekliyor", ilk);

        var ikinci = Metin(await c.CallToolAsync("randevu_olustur", args));
        Assert.Contains("çakışıyor", ikinci);
    }

    [Fact]
    public async Task UygunSaatler_SaatleriListeler()
    {
        await using var c = await Istemci(AnahtarUret("uye@vetklinik.com"));
        var hizmetId = app.Kapsam(sp => sp.GetRequiredService<AppDbContext>().Hizmetler.First(h => h.Ad == "Muayene").Id);
        var gun = DateTime.Today.AddDays(8);
        if (gun.DayOfWeek == DayOfWeek.Sunday) gun = gun.AddDays(1);
        var metin = Metin(await c.CallToolAsync("uygun_saatler", new Dictionary<string, object?> { ["hizmetId"] = hizmetId, ["tarih"] = gun.ToString("yyyy-MM-dd") }));
        Assert.Contains("Dr. Ayşe Yılmaz", metin);
        Assert.Contains("09:00", metin);
    }
}
