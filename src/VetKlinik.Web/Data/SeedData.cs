using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

/// <summary>Uygulama ilk açıldığında rolleri, admin hesabını ve örnek verileri oluşturur.</summary>
public static class SeedData
{
    public const string AdminEmail = "B231200033@sakarya.edu.tr";

    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));

        await KullaniciOlustur(userManager, AdminEmail, "sau", "Sistem Yöneticisi", Roller.Admin);

        if (await db.Hizmetler.AnyAsync()) return; // örnek veriler zaten eklenmiş

        db.Klinikler.Add(new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "02645550000",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        var muayene = new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500, Aciklama = "Genel sağlık kontrolü" };
        var asi = new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 300 };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000 };
        var dis = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500 };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 800 };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras);

        var vet1User = await KullaniciOlustur(userManager, "vet1@vetklinik.com", "vet1", "Dr. Ayşe Yılmaz", Roller.Veteriner);
        var vet2User = await KullaniciOlustur(userManager, "vet2@vetklinik.com", "vet2", "Dr. Mehmet Kaya", Roller.Veteriner);

        var vet1 = new Veteriner { AdSoyad = "Dr. Ayşe Yılmaz", Uzmanlik = "Küçük Hayvan", UserId = vet1User.Id };
        vet1.Hizmetler.AddRange(new[] { muayene, asi, dis }.Select(h => new VeterinerHizmet { Hizmet = h }));
        var vet2 = new Veteriner { AdSoyad = "Dr. Mehmet Kaya", Uzmanlik = "Cerrahi", UserId = vet2User.Id };
        vet2.Hizmetler.AddRange(new[] { muayene, kisir, tiras }.Select(h => new VeterinerHizmet { Hizmet = h }));

        foreach (var vet in new[] { vet1, vet2 })
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Saturday; gun++)
                vet.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });
        db.Veterinerler.AddRange(vet1, vet2);

        var uye = await KullaniciOlustur(userManager, "uye@vetklinik.com", "uye", "Ali Demir", Roller.Uye);
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new EvcilHayvan { SahipId = uye.Id, Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", DogumTarihi = bugun.AddYears(-2), Kilo = 4.2m };
        pamuk.Asilar.Add(new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) });
        pamuk.Asilar.Add(new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) });
        var karabas = new EvcilHayvan { SahipId = uye.Id, Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", DogumTarihi = bugun.AddYears(-4), Kilo = 45m };
        karabas.Asilar.Add(new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-13), SonrakiDozTarihi = bugun.AddMonths(-1) });
        db.EvcilHayvanlar.AddRange(pamuk, karabas);

        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> KullaniciOlustur(UserManager<AppUser> um, string email, string sifre, string adSoyad, string rol)
    {
        var user = await um.FindByEmailAsync(email);
        if (user != null) return user;
        user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await um.CreateAsync(user, sifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(user, rol);
        return user;
    }
}
