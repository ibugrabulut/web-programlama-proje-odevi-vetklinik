using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>Veteriner hekim sorguları ve hizmet ataması.</summary>
public class VeterinerService
{
    private readonly AppDbContext _db;
    public VeterinerService(AppDbContext db) => _db = db;

    /// <summary>Veterinerleri (isteğe bağlı uzmanlık filtresiyle) hizmetleriyle birlikte listeler.</summary>
    public IQueryable<Veteriner> Listele(string? uzmanlik = null, int? hizmetId = null) =>
        _db.Veterinerler
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .Where(v => string.IsNullOrEmpty(uzmanlik) || v.Uzmanlik.Contains(uzmanlik))
            .Where(v => hizmetId == null || v.Hizmetler.Any(h => h.HizmetId == hizmetId))
            .OrderBy(v => v.AdSoyad);

    public Task<Veteriner?> GetirAsync(int id) =>
        _db.Veterinerler
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .Include(v => v.Musaitlikler)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

    /// <summary>Giriş yapan veteriner kullanıcısının hekim kaydı.</summary>
    public Task<Veteriner?> UserIdIleAsync(string userId) =>
        _db.Veterinerler.FirstOrDefaultAsync(v => v.UserId == userId);

    /// <summary>Veterinerin verebildiği hizmetleri verilen listeyle değiştirir.</summary>
    public async Task HizmetleriAyarlaAsync(int veterinerId, IEnumerable<int> hizmetIdler)
    {
        var mevcut = _db.VeterinerHizmetleri.Where(x => x.VeterinerId == veterinerId);
        _db.VeterinerHizmetleri.RemoveRange(mevcut);
        foreach (var id in hizmetIdler.Distinct())
            _db.VeterinerHizmetleri.Add(new VeterinerHizmet { VeterinerId = veterinerId, HizmetId = id });
        await _db.SaveChangesAsync();
    }

    /// <summary>Randevusu olan veteriner silinemez (geçmiş kayıtlar korunur).</summary>
    public async Task<string?> SilAsync(int id)
    {
        var v = await _db.Veterinerler.FindAsync(id);
        if (v == null) return "Veteriner bulunamadı.";
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return "Bu veterinerin randevuları olduğu için silinemez.";
        _db.Veterinerler.Remove(v);
        await _db.SaveChangesAsync();
        return null;
    }
}
