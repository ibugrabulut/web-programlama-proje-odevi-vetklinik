using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>
/// Kullanıcıların MCP istemcilerine (Claude Desktop, VS Code...) verdiği kişisel erişim anahtarları.
/// Anahtar yalnızca üretildiği anda bir kez gösterilir; veritabanında SHA-256 hash'i saklanır.
/// </summary>
public class McpAnahtarService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _zaman;

    public McpAnahtarService(AppDbContext db, TimeProvider zaman)
    {
        _db = db;
        _zaman = zaman;
    }

    /// <summary>Kullanıcı için yeni anahtar üretir (varsa eskisi geçersiz olur) ve ham anahtarı döner.</summary>
    public async Task<string> UretAsync(string userId)
    {
        _db.McpAnahtarlari.RemoveRange(_db.McpAnahtarlari.Where(a => a.UserId == userId));
        var anahtar = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        _db.McpAnahtarlari.Add(new McpAnahtar { UserId = userId, AnahtarHash = Hash(anahtar), Olusturma = _zaman.GetLocalNow().DateTime });
        await _db.SaveChangesAsync();
        return anahtar;
    }

    /// <summary>Anahtar geçerliyse sahibinin kullanıcı Id'sini, değilse null döner.</summary>
    public async Task<string?> DogrulaAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar)) return null;
        var hash = Hash(anahtar.Trim());
        return await _db.McpAnahtarlari.Where(a => a.AnahtarHash == hash).Select(a => a.UserId).FirstOrDefaultAsync();
    }

    public Task<McpAnahtar?> MevcutAsync(string userId) =>
        _db.McpAnahtarlari.FirstOrDefaultAsync(a => a.UserId == userId);

    public async Task SilAsync(string userId)
    {
        _db.McpAnahtarlari.RemoveRange(_db.McpAnahtarlari.Where(a => a.UserId == userId));
        await _db.SaveChangesAsync();
    }

    private static string Hash(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}
