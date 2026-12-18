using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class RaporTests
{
    [Fact]
    public async Task HizmetCiro_ReddedilenSayilmaz_SiralamaCiroyaGore()
    {
        var db = TestDb.Olustur();
        TestDb.Kullanici(db, "sahip");
        var muayene = new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500 };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000 };
        var vet = new Veteriner { AdSoyad = "V", Uzmanlik = "U" };
        var h = new EvcilHayvan { SahipId = "sahip", Ad = "P", Tur = "K", Irk = "T", DogumTarihi = new(2024, 1, 1), Kilo = 1 };
        db.AddRange(muayene, kisir, vet, h);
        db.SaveChanges();
        Randevu R(Hizmet hz, RandevuDurum d, decimal ucret, int gun) => new()
        {
            EvcilHayvanId = h.Id, HizmetId = hz.Id, VeterinerId = vet.Id, Durum = d, Ucret = ucret,
            SureDakika = hz.SureDakika, Baslangic = new DateTime(2026, 12, gun, 10, 0, 0)
        };
        db.Randevular.AddRange(
            R(muayene, RandevuDurum.Tamamlandi, 500, 1),
            R(muayene, RandevuDurum.Onaylandi, 450, 2),
            R(muayene, RandevuDurum.Reddedildi, 500, 3),
            R(kisir, RandevuDurum.Tamamlandi, 3000, 4),
            R(kisir, RandevuDurum.Bekliyor, 3000, 5));
        db.SaveChanges();

        var rapor = await new RaporService(db).HizmetCiroAsync(null, null);

        Assert.Equal(2, rapor.Count);
        Assert.Equal(new HizmetCiro(kisir.Id, "Kısırlaştırma", 1, 3000m), rapor[0]);
        Assert.Equal(new HizmetCiro(muayene.Id, "Muayene", 2, 950m), rapor[1]);

        var aralik = await new RaporService(db).HizmetCiroAsync(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3));
        Assert.Equal(new HizmetCiro(muayene.Id, "Muayene", 1, 450m), Assert.Single(aralik));
    }
}
