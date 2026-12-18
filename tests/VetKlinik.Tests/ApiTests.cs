using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Tests;

public class ApiTests : IClassFixture<TestUygulama>
{
    readonly TestUygulama app;
    public ApiTests(TestUygulama app) => this.app = app;

    int HayvanId(string ad) => app.Kapsam(sp => sp.GetRequiredService<AppDbContext>().EvcilHayvanlar.First(e => e.Ad == ad).Id);
    int HizmetId(string ad) => app.Kapsam(sp => sp.GetRequiredService<AppDbContext>().Hizmetler.First(e => e.Ad == ad).Id);

    // Yarından sonraki ilk pazartesi-cumartesi günü (seed: 09:00-17:00 müsait)
    static DateTime IsGunu(int ileri)
    {
        var d = DateTime.Today.AddDays(ileri);
        while (d.DayOfWeek == DayOfWeek.Sunday) d = d.AddDays(1);
        return d;
    }

    [Fact]
    public async Task Veterinerler_200_DtoDoner()
    {
        var res = await app.Istemci().GetAsync("/api/veterinerler");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.Content.ReadAsStringAsync();
        var liste = JsonDocument.Parse(json).RootElement;
        Assert.Equal(2, liste.GetArrayLength());
        var ilk = liste[0];
        Assert.True(ilk.TryGetProperty("adSoyad", out _));
        Assert.True(ilk.TryGetProperty("hizmetler", out var hz) && hz.ValueKind == JsonValueKind.Array);
        Assert.False(ilk.TryGetProperty("userId", out _)); // entity değil DTO
    }

    [Fact]
    public async Task Veterinerler_UzmanlikFiltresi()
    {
        var liste = await app.Istemci().GetFromJsonAsync<JsonElement>("/api/veterinerler?uzmanlik=Cerrahi");
        Assert.Equal(1, liste.GetArrayLength());
        Assert.Equal("Dr. Mehmet Kaya", liste[0].GetProperty("adSoyad").GetString());
    }

    [Fact]
    public async Task UygunSaatler_OlmayanHizmet_404()
    {
        var res = await app.Istemci().GetAsync($"/api/randevular/uygun-saatler?hizmetId=9999&tarih={IsGunu(2):yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task UygunSaatler_GecersizTarih_400()
    {
        var res = await app.Istemci().GetAsync($"/api/randevular/uygun-saatler?hizmetId={HizmetId("Muayene")}&tarih=abc");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task UygunHekimler_HizmetVerenHekimlerDoner()
    {
        var liste = await app.Istemci().GetFromJsonAsync<JsonElement>($"/api/veterinerler/uygun?hizmetId={HizmetId("Kısırlaştırma")}&tarih={IsGunu(3):yyyy-MM-dd}");
        Assert.Equal(1, liste.GetArrayLength());
        Assert.Equal("Dr. Mehmet Kaya", liste[0].GetProperty("adSoyad").GetString());
        Assert.True(liste[0].GetProperty("bosSaatSayisi").GetInt32() > 0);
    }

    [Fact]
    public async Task Asilar_Sahibi_200()
    {
        var res = await app.Istemci("uye@vetklinik.com").GetAsync($"/api/hayvanlar/{HayvanId("Pamuk")}/asilar");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var t = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pamuk", t.GetProperty("hayvanAdi").GetString());
        Assert.Equal(2, t.GetProperty("yaklasan").GetArrayLength());
    }

    [Fact]
    public async Task Asilar_BaskaSahip_404()
    {
        app.Kapsam(sp =>
        {
            var um = sp.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<AppUser>>();
            if (um.FindByEmailAsync("baska@test.com").Result == null)
            {
                var u = new AppUser { UserName = "baska@test.com", Email = "baska@test.com" };
                um.CreateAsync(u, "123").Wait();
                um.AddToRoleAsync(u, Roller.Uye).Wait();
            }
            return 0;
        });
        var res = await app.Istemci("baska@test.com").GetAsync($"/api/hayvanlar/{HayvanId("Pamuk")}/asilar");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Asilar_GirisYok_401()
    {
        var res = await app.Istemci().GetAsync($"/api/hayvanlar/{HayvanId("Pamuk")}/asilar");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task RandevuOlustur_Gecerli_201_SonraCakisma_400()
    {
        var c = app.Istemci("uye@vetklinik.com");
        var vetId = app.Kapsam(sp => sp.GetRequiredService<AppDbContext>().Veterinerler.First(v => v.AdSoyad == "Dr. Ayşe Yılmaz").Id);
        var body = new { evcilHayvanId = HayvanId("Pamuk"), hizmetId = HizmetId("Muayene"), veterinerId = vetId, baslangic = IsGunu(5).AddHours(14) };

        var res = await c.PostAsJsonAsync("/api/randevular", body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        var dto = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Bekliyor", dto.GetProperty("durum").GetString());

        var tekrar = await c.PostAsJsonAsync("/api/randevular", body);
        Assert.Equal(HttpStatusCode.BadRequest, tekrar.StatusCode);
        var hata = await tekrar.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("çakışıyor", hata.GetProperty("hata").GetString());
    }

    [Fact]
    public async Task HizmetCiro_Admin_200_Uye_403()
    {
        Assert.Equal(HttpStatusCode.OK, (await app.Istemci("B231200033@sakarya.edu.tr").GetAsync("/api/raporlar/hizmet-ciro")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Istemci("uye@vetklinik.com").GetAsync("/api/raporlar/hizmet-ciro")).StatusCode);
    }
}
