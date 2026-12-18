using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Aşı kaydı CRUD. Üye yalnızca kendi hayvanına; Admin ve Veteriner tüm hayvanlara kayıt girebilir.</summary>
[Authorize]
public class AsiController : Controller
{
    private readonly AsiService _asilar;
    private readonly EvcilHayvanService _hayvanlar;

    public AsiController(AsiService asilar, EvcilHayvanService hayvanlar)
    {
        _asilar = asilar;
        _hayvanlar = hayvanlar;
    }

    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await YetkiliHayvan(hayvanId);
        if (hayvan == null) return NotFound();
        ViewBag.Hayvan = hayvan;
        return View("Form", new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        var hayvan = await YetkiliHayvan(kayit.EvcilHayvanId);
        if (hayvan == null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View("Form", kayit);
        }
        await _asilar.EkleAsync(kayit);
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await YetkiliKayit(id);
        if (kayit == null) return NotFound();
        ViewBag.Hayvan = kayit.EvcilHayvan;
        return View("Form", kayit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        var kayit = await YetkiliKayit(id);
        if (kayit == null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = kayit.EvcilHayvan;
            form.Id = id;
            form.EvcilHayvanId = kayit.EvcilHayvanId;
            return View("Form", form);
        }
        await _asilar.GuncelleAsync(kayit, form);
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await YetkiliKayit(id);
        if (kayit == null) return NotFound();
        await _asilar.SilAsync(kayit);
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    private Task<EvcilHayvan?> YetkiliHayvan(int hayvanId) =>
        _hayvanlar.GetirAsync(hayvanId, User.Id(), User.TumHayvanlariGorebilir());

    private async Task<AsiKaydi?> YetkiliKayit(int id)
    {
        var kayit = await _asilar.GetirAsync(id);
        if (kayit == null || await YetkiliHayvan(kayit.EvcilHayvanId) == null) return null;
        return kayit;
    }
}
