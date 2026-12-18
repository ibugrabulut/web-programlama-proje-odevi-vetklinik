using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

/// <summary>Klinik bilgileri ve çalışma saatleri (tek klinik).</summary>
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly AppDbContext _db;
    public KlinikController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Duzenle() =>
        View(await _db.Klinikler.FirstOrDefaultAsync() ?? new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(Klinik form)
    {
        if (form.KapanisSaati <= form.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılıştan sonra olmalıdır.");
        if (!ModelState.IsValid) return View(form);

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null) _db.Klinikler.Add(klinik = new Klinik());
        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(Duzenle));
    }
}
