using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Tests;

/// <summary>Her test için boş, bellekte çalışan bir SQLite veritabanı oluşturur.</summary>
public static class TestDb
{
    public static AppDbContext Olustur()
    {
        var baglanti = new SqliteConnection("DataSource=:memory:");
        baglanti.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(baglanti).Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static AppUser Kullanici(AppDbContext db, string id)
    {
        var u = new AppUser { Id = id, UserName = id + "@test.com", Email = id + "@test.com", AdSoyad = id };
        db.Users.Add(u);
        db.SaveChanges();
        return u;
    }
}
