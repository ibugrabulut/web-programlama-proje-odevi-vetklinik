using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

/// <summary>Hizmet CRUD işlemleri (yalnızca Admin).</summary>
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly AppDbContext _db;
    public HizmetController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());

    public IActionResult Olustur() => View("Form", new Hizmet { SureDakika = 30 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid) return View("Form", hizmet);
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View("Form", hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet form)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        form.Id = id;
        if (!ModelState.IsValid) return View("Form", form);
        hizmet.Ad = form.Ad;
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi. (Mevcut randevuların süre ve ücreti değişmez.)";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName("Sil"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }
        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
