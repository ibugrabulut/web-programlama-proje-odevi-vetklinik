using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Admin paneli: özet, tüm randevular (onay/red), tüm evcil hayvanlar ve ciro raporu.</summary>
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly RandevuService _randevular;
    private readonly RaporService _rapor;
    private readonly EvcilHayvanService _hayvanlar;

    public AdminController(AppDbContext db, RandevuService randevular, RaporService rapor, EvcilHayvanService hayvanlar)
    {
        _db = db;
        _randevular = randevular;
        _rapor = rapor;
        _hayvanlar = hayvanlar;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
        ViewBag.UyeSayisi = (await _db.UserRoles.Join(_db.Roles.Where(r => r.Name == Roller.Uye), ur => ur.RoleId, r => r.Id, (ur, r) => ur).CountAsync());
        var bekleyenler = await RandevuSorgusu(_randevular.Tumu())
            .Where(r => r.Durum == RandevuDurum.Bekliyor)
            .OrderBy(r => r.Baslangic)
            .ToListAsync();
        return View(bekleyenler);
    }

    public async Task<IActionResult> Randevular(RandevuDurum? durum, int? veterinerId)
    {
        var sorgu = RandevuSorgusu(_randevular.Tumu());
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum);
        if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        ViewBag.Veterinerler = await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Durum = durum;
        ViewBag.VeterinerId = veterinerId;
        return View(await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurum durum, string? donus)
    {
        var sonuc = await _randevular.DurumDegistirAsync(id, durum, "", admin: true);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? $"Randevu durumu: {Helpers.Bicim.Durum(durum)}" : sonuc.Hata;
        return donus == "panel" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Randevular));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuSil(int id)
    {
        var r = await _db.Randevular.FindAsync(id);
        if (r == null) return NotFound();
        _db.Randevular.Remove(r);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Randevular));
    }

    public async Task<IActionResult> Hayvanlar() => View(await _hayvanlar.Tumu().ToListAsync());

    public async Task<IActionResult> Rapor(DateOnly? baslangic, DateOnly? bitis)
    {
        ViewBag.Baslangic = baslangic;
        ViewBag.Bitis = bitis;
        return View(await _rapor.HizmetCiroAsync(baslangic, bitis));
    }

    private static IQueryable<Randevu> RandevuSorgusu(IQueryable<Randevu> q) =>
        q.Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
         .Include(r => r.Hizmet)
         .Include(r => r.Veteriner);
}
