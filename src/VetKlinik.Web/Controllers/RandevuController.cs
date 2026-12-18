using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>Üyenin randevuları: listeleme, yeni randevu, detay ve iptal.</summary>
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly RandevuService _randevular;
    private readonly EvcilHayvanService _hayvanlar;
    private readonly AppDbContext _db;

    public RandevuController(RandevuService randevular, EvcilHayvanService hayvanlar, AppDbContext db)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _db = db;
    }

    public async Task<IActionResult> Index() =>
        View(await Sorgu().OrderByDescending(r => r.Baslangic).ToListAsync());

    public async Task<IActionResult> Detay(int id)
    {
        var r = await Sorgu().FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? NotFound() : View(r);
    }

    public async Task<IActionResult> Olustur(int? hayvanId)
    {
        await FormVerileri();
        return View(new RandevuOlusturViewModel
        {
            EvcilHayvanId = hayvanId ?? 0,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuOlusturViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            // Tüm kurallar (müsaitlik, çakışma, sahiplik) servis katmanında kontrol edilir.
            var sonuc = await _randevular.OlusturAsync(User.Id(), model.EvcilHayvanId, model.HizmetId, model.VeterinerId, baslangic);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Onay bekleniyor.";
                return RedirectToAction(nameof(Detay), new { id = sonuc.Deger!.Id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }
        await FormVerileri();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevular.IptalAsync(id, User.Id());
        if (!sonuc.Basarili && sonuc.Hata == "Randevu bulunamadı.") return NotFound();
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Randevu iptal edildi." : sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private IQueryable<Randevu> Sorgu() =>
        _randevular.SahibinRandevulari(User.Id())
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);

    private async Task FormVerileri()
    {
        ViewBag.Hayvanlar = await _hayvanlar.Listele(User.Id()).ToListAsync();
        ViewBag.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
