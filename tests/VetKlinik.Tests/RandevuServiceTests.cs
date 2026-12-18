using Microsoft.Extensions.Time.Testing;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class RandevuServiceTests
{
    // 15.12.2026 Salı 08:00 → "şimdi". Randevular 16.12.2026 Çarşamba için alınır.
    static readonly DateTime Carsamba = new(2026, 12, 16);
    readonly AppDbContext db = TestDb.Olustur();
    readonly RandevuService servis;
    readonly Hizmet muayene, kisir, dis;
    readonly Veteriner vet, vet2;
    readonly EvcilHayvan pamuk;

    public RandevuServiceTests()
    {
        var zaman = new FakeTimeProvider(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero));
        zaman.SetLocalTimeZone(TimeZoneInfo.Utc);
        servis = new RandevuService(db, zaman);

        TestDb.Kullanici(db, "sahip");
        TestDb.Kullanici(db, "baska");
        TestDb.Kullanici(db, "vetuser");
        TestDb.Kullanici(db, "vet2user");

        muayene = new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500 };
        kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000 };
        dis = new Hizmet { Ad = "Diş", SureDakika = 60, Ucret = 1500 };
        db.Hizmetler.AddRange(muayene, kisir, dis);

        vet = new Veteriner { AdSoyad = "Vet Bir", Uzmanlik = "Küçük Hayvan", UserId = "vetuser" };
        vet.Hizmetler.Add(new VeterinerHizmet { Hizmet = muayene });
        vet.Hizmetler.Add(new VeterinerHizmet { Hizmet = kisir });
        for (var g = DayOfWeek.Monday; g <= DayOfWeek.Saturday; g++)
            vet.Musaitlikler.Add(new Musaitlik { Gun = g, Baslangic = new(9, 0), Bitis = new(12, 0) });
        vet2 = new Veteriner { AdSoyad = "Vet İki", Uzmanlik = "Cerrahi", UserId = "vet2user" };
        db.Veterinerler.AddRange(vet, vet2);

        pamuk = new EvcilHayvan { SahipId = "sahip", Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", DogumTarihi = new(2024, 1, 1), Kilo = 4 };
        db.EvcilHayvanlar.Add(pamuk);
        db.SaveChanges();
    }

    Task<Sonuc<Randevu>> Al(int saat, int dakika, Hizmet? h = null, string sahip = "sahip", DateTime? gun = null) =>
        servis.OlusturAsync(sahip, pamuk.Id, (h ?? muayene).Id, vet.Id, (gun ?? Carsamba).AddHours(saat).AddMinutes(dakika));

    [Fact]
    public async Task Olustur_UygunSaat_BekliyorDurumundaOlusur()
    {
        var s = await Al(10, 0);
        Assert.True(s.Basarili, s.Hata);
        Assert.Equal(RandevuDurum.Bekliyor, s.Deger!.Durum);
        Assert.Equal(500m, s.Deger.Ucret);
        Assert.Equal(30, s.Deger.SureDakika);
        Assert.Equal(1, db.Randevular.Count());
    }

    [Fact]
    public async Task Olustur_CakisanSaat_Hata()
    {
        await Al(10, 0);
        var s = await Al(10, 15);
        Assert.False(s.Basarili);
        Assert.Equal("Seçilen saat başka bir randevuyla çakışıyor (10:00-10:30).", s.Hata);
    }

    [Fact]
    public async Task Olustur_UzunHizmetOncekiRandevuyuKapsiyor_Hata()
    {
        await Al(10, 0);
        var s = await Al(9, 0, kisir); // 09:00-10:30, 10:00 randevusunu kapsar
        Assert.False(s.Basarili);
        Assert.Contains("çakışıyor", s.Hata);
    }

    [Fact]
    public async Task Olustur_BitisiBitisikSaat_Basarili()
    {
        await Al(10, 0);
        var s = await Al(10, 30);
        Assert.True(s.Basarili, s.Hata);
    }

    [Fact]
    public async Task Olustur_SureMusaitligiTasiyor_Hata()
    {
        var s = await Al(11, 0, kisir); // 11:00-12:30, müsaitlik 12:00'de biter
        Assert.False(s.Basarili);
        Assert.Equal("Veteriner bu saatte müsait değil.", s.Hata);
    }

    [Fact]
    public async Task Olustur_ReddedilenRandevuCakismaSayilmaz()
    {
        var ilk = await Al(10, 0);
        ilk.Deger!.Durum = RandevuDurum.Reddedildi;
        await db.SaveChangesAsync();
        var s = await Al(10, 0);
        Assert.True(s.Basarili, s.Hata);
    }

    [Fact]
    public async Task Olustur_IptalEdilenRandevuCakismaSayilmaz()
    {
        var ilk = await Al(10, 0);
        await servis.IptalAsync(ilk.Deger!.Id, "sahip");
        Assert.True((await Al(10, 0)).Basarili);
    }

    [Fact]
    public async Task Olustur_15DakikaIzgarasiDisindaSaat_Hata()
    {
        var s = await servis.OlusturAsync("sahip", pamuk.Id, muayene.Id, vet.Id, Carsamba.AddHours(10).AddMinutes(7).AddSeconds(33));
        Assert.Equal("Randevu saati 15 dakikalık aralıklarla seçilmelidir (ör. 10:00, 10:15).", s.Hata);
    }

    [Fact]
    public async Task Olustur_UtcZaman_YerelSaateCevrilir()
    {
        // Testte yerel saat dilimi UTC; UTC olarak işaretli 10:00 → yerel 10:00 kabul edilir ve Unspecified saklanır.
        var s = await servis.OlusturAsync("sahip", pamuk.Id, muayene.Id, vet.Id, DateTime.SpecifyKind(Carsamba.AddHours(10), DateTimeKind.Utc));
        Assert.True(s.Basarili, s.Hata);
        Assert.Equal(DateTimeKind.Unspecified, s.Deger!.Baslangic.Kind);
        Assert.Equal(10, s.Deger.Baslangic.Hour);
    }

    [Fact]
    public async Task Olustur_GecmisTarih_Hata()
    {
        var s = await Al(10, 0, gun: new DateTime(2026, 12, 14));
        Assert.Equal("Bu tarih geçmişte kalıyor.", s.Hata);
    }

    [Fact]
    public async Task Olustur_PazarGunu_Hata()
    {
        var s = await Al(10, 0, gun: new DateTime(2026, 12, 20));
        Assert.Equal("Veteriner bu saatte müsait değil.", s.Hata);
    }

    [Fact]
    public async Task Olustur_VeterinerHizmetVermiyor_Hata()
    {
        var s = await Al(10, 0, dis);
        Assert.Equal("Veteriner bu hizmeti vermiyor.", s.Hata);
    }

    [Fact]
    public async Task Olustur_BaskaninHayvani_Hata()
    {
        var s = await Al(10, 0, sahip: "baska");
        Assert.Equal("Evcil hayvan bulunamadı.", s.Hata);
        Assert.Equal(0, db.Randevular.Count());
    }

    [Fact]
    public async Task UygunSaatler_DoluSlotlarHaric()
    {
        await Al(10, 0);
        var slotlar = await servis.UygunSaatlerAsync(muayene.Id, DateOnly.FromDateTime(Carsamba));
        var saatler = slotlar.Where(x => x.VeterinerId == vet.Id).Select(x => x.Baslangic.ToString("HH:mm")).ToList();
        Assert.Contains("09:30", saatler);
        Assert.DoesNotContain("09:45", saatler);
        Assert.DoesNotContain("10:00", saatler);
        Assert.DoesNotContain("10:15", saatler);
        Assert.Contains("10:30", saatler);
        Assert.Equal("11:30", saatler.Last());
        Assert.DoesNotContain(slotlar, x => x.VeterinerId == vet2.Id); // vet2 muayene vermiyor
    }

    [Fact]
    public async Task Onayla_BaskaVeteriner_Hata()
    {
        var r = (await Al(10, 0)).Deger!;
        var s = await servis.DurumDegistirAsync(r.Id, RandevuDurum.Onaylandi, "vet2user", admin: false);
        Assert.Equal("Bu işlem için yetkiniz yok.", s.Hata);
        Assert.Equal(RandevuDurum.Bekliyor, db.Randevular.Single().Durum);
    }

    [Fact]
    public async Task Onayla_KendiVeterineri_Basarili()
    {
        var r = (await Al(10, 0)).Deger!;
        var s = await servis.DurumDegistirAsync(r.Id, RandevuDurum.Onaylandi, "vetuser", admin: false);
        Assert.True(s.Basarili, s.Hata);
        Assert.Equal(RandevuDurum.Onaylandi, s.Deger!.Durum);
    }

    [Fact]
    public async Task Tamamla_BekleyenRandevu_Hata()
    {
        var r = (await Al(10, 0)).Deger!;
        var s = await servis.DurumDegistirAsync(r.Id, RandevuDurum.Tamamlandi, "vetuser", admin: false);
        Assert.False(s.Basarili);
    }

    [Fact]
    public async Task NotGir_TamamlanmamisRandevu_Hata()
    {
        var r = (await Al(10, 0)).Deger!;
        var s = await servis.NotGirAsync(r.Id, "Sağlıklı", "vetuser", admin: false);
        Assert.False(s.Basarili);
    }

    [Fact]
    public async Task NotGir_TamamlananRandevu_Kaydedilir()
    {
        var r = (await Al(10, 0)).Deger!;
        await servis.DurumDegistirAsync(r.Id, RandevuDurum.Onaylandi, "vetuser", false);
        await servis.DurumDegistirAsync(r.Id, RandevuDurum.Tamamlandi, "vetuser", false);
        var s = await servis.NotGirAsync(r.Id, "Sağlıklı", "vetuser", false);
        Assert.True(s.Basarili, s.Hata);
        Assert.Equal("Sağlıklı", db.Randevular.Single().MuayeneNotu);
    }

    [Fact]
    public async Task Iptal_BaskaSahip_Hata()
    {
        var r = (await Al(10, 0)).Deger!;
        var s = await servis.IptalAsync(r.Id, "baska");
        Assert.False(s.Basarili);
        Assert.Equal(RandevuDurum.Bekliyor, db.Randevular.Single().Durum);
    }
}
