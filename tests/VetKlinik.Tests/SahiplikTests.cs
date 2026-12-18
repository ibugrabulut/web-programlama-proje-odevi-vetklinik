using Microsoft.Extensions.Time.Testing;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class SahiplikTests
{
    readonly AppDbContext db = TestDb.Olustur();
    readonly FakeTimeProvider zaman = new(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero));
    readonly EvcilHayvanService hayvanlar;
    readonly AsiService asilar;
    readonly EvcilHayvan pamuk;

    public SahiplikTests()
    {
        zaman.SetLocalTimeZone(TimeZoneInfo.Utc);
        hayvanlar = new EvcilHayvanService(db);
        asilar = new AsiService(db, zaman);
        TestDb.Kullanici(db, "sahip");
        TestDb.Kullanici(db, "baska");
        pamuk = new EvcilHayvan { SahipId = "sahip", Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", DogumTarihi = new(2024, 1, 1), Kilo = 4 };
        pamuk.Asilar.Add(new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = new(2026, 1, 10), SonrakiDozTarihi = new(2026, 12, 1) });
        pamuk.Asilar.Add(new AsiKaydi { AsiAdi = "Karma", YapildigiTarih = new(2026, 3, 1), SonrakiDozTarihi = new(2027, 3, 1) });
        pamuk.Asilar.Add(new AsiKaydi { AsiAdi = "Parazit", YapildigiTarih = new(2026, 6, 1), SonrakiDozTarihi = new(2026, 12, 20) });
        db.EvcilHayvanlar.Add(pamuk);
        db.EvcilHayvanlar.Add(new EvcilHayvan { SahipId = "baska", Ad = "Boncuk", Tur = "Kedi", Irk = "Van", DogumTarihi = new(2023, 1, 1), Kilo = 3 });
        db.SaveChanges();
    }

    [Fact]
    public async Task Getir_BaskaSahip_Null()
    {
        Assert.Null(await hayvanlar.GetirAsync(pamuk.Id, "baska", tumunuGorebilir: false));
        Assert.NotNull(await hayvanlar.GetirAsync(pamuk.Id, "sahip", tumunuGorebilir: false));
    }

    [Fact]
    public async Task Getir_Admin_HerkesiGorur()
    {
        Assert.NotNull(await hayvanlar.GetirAsync(pamuk.Id, "admin", tumunuGorebilir: true));
    }

    [Fact]
    public void Listele_YalnizcaKendiHayvanlari()
    {
        Assert.Equal(new[] { "Pamuk" }, hayvanlar.Listele("sahip").Select(h => h.Ad).ToArray());
    }

    [Fact]
    public async Task AdIleGetir_BuyukKucukHarfDuyarsiz()
    {
        Assert.Equal(pamuk.Id, (await hayvanlar.AdIleGetirAsync("pamuk", "sahip"))?.Id);
        Assert.Null(await hayvanlar.AdIleGetirAsync("Boncuk", "sahip"));
    }

    [Fact]
    public async Task Sil_BaskaSahip_Basarisiz()
    {
        Assert.False((await hayvanlar.SilAsync(pamuk.Id, "baska")).Basarili);
        Assert.Equal(2, db.EvcilHayvanlar.Count());
    }

    [Fact]
    public async Task Sil_TamamlanmisRandevusuVar_SilinmezGecmisKorunur()
    {
        var (h, v) = HizmetVeVet();
        db.Randevular.Add(new Randevu { EvcilHayvanId = pamuk.Id, HizmetId = h.Id, VeterinerId = v.Id, Durum = RandevuDurum.Tamamlandi, Baslangic = new(2026, 12, 1, 10, 0, 0), SureDakika = 30, Ucret = 500 });
        db.SaveChanges();
        var s = await hayvanlar.SilAsync(pamuk.Id, "sahip");
        Assert.False(s.Basarili);
        Assert.Contains("geçmiş", s.Hata);
        Assert.Equal(1, db.Randevular.Count());
    }

    [Fact]
    public async Task Sil_YalnizcaBekleyenRandevusuVar_Silinir()
    {
        var (h, v) = HizmetVeVet();
        db.Randevular.Add(new Randevu { EvcilHayvanId = pamuk.Id, HizmetId = h.Id, VeterinerId = v.Id, Durum = RandevuDurum.Bekliyor, Baslangic = new(2026, 12, 20, 10, 0, 0), SureDakika = 30, Ucret = 500 });
        db.SaveChanges();
        Assert.True((await hayvanlar.SilAsync(pamuk.Id, "sahip")).Basarili);
        Assert.Equal(0, db.Randevular.Count());
    }

    [Fact]
    public async Task Ekle_FormdanGelenIcIceRandevuVeAsilarKaydedilmez()
    {
        // Over-posting: formda Randevular[0].* alanları gönderilse bile randevu oluşmamalı.
        var (h, v) = HizmetVeVet();
        var yeni = new EvcilHayvan { Ad = "Yeni", Tur = "Kedi", Irk = "X", DogumTarihi = new(2025, 1, 1), Kilo = 2 };
        yeni.Randevular.Add(new Randevu { HizmetId = h.Id, VeterinerId = v.Id, Durum = RandevuDurum.Tamamlandi, Baslangic = new(2020, 1, 5, 3, 0, 0), SureDakika = 600, Ucret = 999999 });
        yeni.Asilar.Add(new AsiKaydi { AsiAdi = "Sahte", YapildigiTarih = new(2025, 1, 1) });
        await hayvanlar.EkleAsync(yeni, "sahip");
        Assert.Equal(0, db.Randevular.Count());
        Assert.DoesNotContain(db.AsiKayitlari, a => a.AsiAdi == "Sahte");
    }

    [Fact]
    public async Task AsiEkle_FormdanGelenIcIceHayvanKaydedilmez()
    {
        // Over-posting: EvcilHayvan.* alanlarıyla başkası adına yeni hayvan oluşturulamamalı.
        var kayit = new AsiKaydi
        {
            EvcilHayvanId = pamuk.Id, AsiAdi = "Kuduz", YapildigiTarih = new(2026, 12, 1),
            EvcilHayvan = new EvcilHayvan { Ad = "Enjekte", Tur = "a", Irk = "b", Kilo = 1, SahipId = "baska" }
        };
        await asilar.EkleAsync(kayit);
        Assert.Equal(2, db.EvcilHayvanlar.Count());
        Assert.Equal(pamuk.Id, db.AsiKayitlari.Single(a => a.Id == kayit.Id).EvcilHayvanId);
    }

    (Hizmet, Veteriner) HizmetVeVet()
    {
        var h = new Hizmet { Ad = "M", SureDakika = 30, Ucret = 500 };
        var v = new Veteriner { AdSoyad = "V", Uzmanlik = "U" };
        db.AddRange(h, v);
        db.SaveChanges();
        return (h, v);
    }

    [Fact]
    public async Task Takvim_GecmisVeYaklasanAyrilir()
    {
        var t = await asilar.TakvimAsync(pamuk.Id);
        Assert.Equal("Pamuk", t.HayvanAdi);
        Assert.Equal(new[] { "Parazit", "Karma" }, t.Yaklasan.Select(a => a.AsiAdi).ToArray());
        Assert.Equal(new[] { "Parazit", "Karma", "Kuduz" }, t.Gecmis.Select(a => a.AsiAdi).ToArray());
        Assert.Equal(new[] { "Kuduz" }, t.Geciken.Select(a => a.AsiAdi).ToArray());
    }
}
