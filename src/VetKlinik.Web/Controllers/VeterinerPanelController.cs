using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Veterinerin kendi randevuları: onay/red, tamamlama ve muayene notu.</summary>
[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController : Controller
{
    private readonly RandevuService _randevular;
    private readonly EvcilHayvanService _hayvanlar;

    public VeterinerPanelController(RandevuService randevular, EvcilHayvanService hayvanlar)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
    }

    public async Task<IActionResult> Index(RandevuDurum? durum)
    {
        var q = Sorgu();
        if (durum.HasValue) q = q.Where(r => r.Durum == durum);
        ViewBag.Durum = durum;
        return View(await q.OrderBy(r => r.Durum).ThenBy(r => r.Baslangic).ToListAsync());
    }

    public async Task<IActionResult> Detay(int id)
    {
        var r = await Sorgu().FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? NotFound() : View(r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurum durum)
    {
        var sonuc = await _randevular.DurumDegistirAsync(id, durum, User.Id(), admin: false);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? $"Randevu durumu: {Bicim.Durum(durum)}" : sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Not(int id, string muayeneNotu)
    {
        var sonuc = await _randevular.NotGirAsync(id, muayeneNotu, User.Id(), admin: false);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Muayene notu kaydedildi." : sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    /// <summary>Tüm hastalar (aşı kaydı girmek için).</summary>
    public async Task<IActionResult> Hastalar() => View(await _hayvanlar.Tumu().ToListAsync());

    private IQueryable<Randevu> Sorgu() =>
        _randevular.VeterinerinRandevulari(User.Id())
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);
}
