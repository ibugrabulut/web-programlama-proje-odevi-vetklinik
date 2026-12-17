using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<McpAnahtar> McpAnahtarlari => Set<McpAnahtar>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<VeterinerHizmet>().HasKey(x => new { x.VeterinerId, x.HizmetId });
        b.Entity<VeterinerHizmet>().HasOne(x => x.Veteriner).WithMany(v => v.Hizmetler).HasForeignKey(x => x.VeterinerId);
        b.Entity<VeterinerHizmet>().HasOne(x => x.Hizmet).WithMany(h => h.Veterinerler).HasForeignKey(x => x.HizmetId);

        b.Entity<Veteriner>().HasOne(v => v.User).WithMany().HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Musaitlik>().HasOne(m => m.Veteriner).WithMany(v => v.Musaitlikler).HasForeignKey(m => m.VeterinerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<EvcilHayvan>().HasOne(e => e.Sahip).WithMany().HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<AsiKaydi>().HasOne(a => a.EvcilHayvan).WithMany(e => e.Asilar).HasForeignKey(a => a.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

        // Randevular silinen kayıtlarla birlikte otomatik silinmez; geçmişi korumak için Restrict.
        b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular).HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany().HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });

        b.Entity<McpAnahtar>().HasIndex(a => a.AnahtarHash).IsUnique();
    }
}
