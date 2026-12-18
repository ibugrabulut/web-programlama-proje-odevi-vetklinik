using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>Veteriner hekim CRUD işlemleri ve müsaitlik saatleri (yalnızca Admin).</summary>
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly AppDbContext _db;
    private readonly VeterinerService _veterinerler;
    private readonly UserManager<AppUser> _userManager;

    public VeterinerController(AppDbContext db, VeterinerService veterinerler, UserManager<AppUser> userManager)
    {
        _db = db;
        _veterinerler = veterinerler;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? uzmanlik) =>
        View(await _veterinerler.Listele(uzmanlik).Include(v => v.User).ToListAsync());

    public async Task<IActionResult> Detay(int id)
    {
        var vet = await _veterinerler.GetirAsync(id);
        if (vet == null) return NotFound();
        ViewBag.YeniMusaitlik = new Musaitlik { VeterinerId = id, Gun = DayOfWeek.Monday, Baslangic = new(9, 0), Bitis = new(17, 0) };
        return View(vet);
    }

    public async Task<IActionResult> Olustur() =>
        View("Form", new VeterinerFormViewModel { TumHizmetler = await TumHizmetler() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(VeterinerFormViewModel model)
    {
        if (!string.IsNullOrEmpty(model.Email) && string.IsNullOrEmpty(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Hesap açmak için şifre girin.");
        if (!ModelState.IsValid) return View("Form", await Doldur(model));

        var vet = new Veteriner { AdSoyad = model.AdSoyad, Uzmanlik = model.Uzmanlik, Telefon = model.Telefon };
        if (!string.IsNullOrEmpty(model.Email))
        {
            var hata = await HesapAc(vet, model.Email, model.Sifre!);
            if (hata != null)
            {
                ModelState.AddModelError(nameof(model.Email), hata);
                return View("Form", await Doldur(model));
            }
        }
        _db.Veterinerler.Add(vet);
        await _db.SaveChangesAsync();
        await _veterinerler.HizmetleriAyarlaAsync(vet.Id, model.HizmetIdler);
        TempData["Basari"] = "Veteriner eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction(nameof(Detay), new { id = vet.Id });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var vet = await _veterinerler.GetirAsync(id);
        if (vet == null) return NotFound();
        return View("Form", await Doldur(new VeterinerFormViewModel
        {
            Id = vet.Id, AdSoyad = vet.AdSoyad, Uzmanlik = vet.Uzmanlik, Telefon = vet.Telefon,
            HizmetIdler = vet.Hizmetler.Select(h => h.HizmetId).ToList(),
            Email = vet.User?.Email, HesabiVar = vet.UserId != null
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        var vet = await _veterinerler.GetirAsync(id);
        if (vet == null) return NotFound();
        model.HesabiVar = vet.UserId != null;
        if (!model.HesabiVar && !string.IsNullOrEmpty(model.Email) && string.IsNullOrEmpty(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Hesap açmak için şifre girin.");
        if (!ModelState.IsValid) return View("Form", await Doldur(model));

        vet.AdSoyad = model.AdSoyad;
        vet.Uzmanlik = model.Uzmanlik;
        vet.Telefon = model.Telefon;
        if (!model.HesabiVar && !string.IsNullOrEmpty(model.Email))
        {
            var hata = await HesapAc(vet, model.Email, model.Sifre!);
            if (hata != null)
            {
                ModelState.AddModelError(nameof(model.Email), hata);
                return View("Form", await Doldur(model));
            }
        }
        await _db.SaveChangesAsync();
        await _veterinerler.HizmetleriAyarlaAsync(vet.Id, model.HizmetIdler);
        TempData["Basari"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var vet = await _veterinerler.GetirAsync(id);
        return vet == null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Sil"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hata = await _veterinerler.SilAsync(id);
        if (hata != null) TempData["Hata"] = hata;
        else TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Müsaitlik saatleri ----

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(Musaitlik m)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == m.VeterinerId)) return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Detay), new { id = m.VeterinerId });
        }
        var cakisan = await _db.Musaitlikler.AnyAsync(x => x.VeterinerId == m.VeterinerId && x.Gun == m.Gun
                                                           && x.Baslangic < m.Bitis && m.Baslangic < x.Bitis);
        if (cakisan)
        {
            TempData["Hata"] = "Bu gün için girilen saat aralığı mevcut bir aralıkla çakışıyor.";
            return RedirectToAction(nameof(Detay), new { id = m.VeterinerId });
        }
        _db.Musaitlikler.Add(m);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Detay), new { id = m.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m == null) return NotFound();
        _db.Musaitlikler.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Detay), new { id = m.VeterinerId });
    }

    private Task<List<Hizmet>> TumHizmetler() => _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

    private async Task<VeterinerFormViewModel> Doldur(VeterinerFormViewModel m)
    {
        m.TumHizmetler = await TumHizmetler();
        return m;
    }

    /// <summary>Veteriner için "Veteriner" rolünde bir giriş hesabı açar.</summary>
    private async Task<string?> HesapAc(Veteriner vet, string email, string sifre)
    {
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = vet.AdSoyad };
        var sonuc = await _userManager.CreateAsync(user, sifre);
        if (!sonuc.Succeeded)
            return sonuc.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")
                ? "Bu e-posta ile kayıtlı bir kullanıcı var."
                : string.Join(" ", sonuc.Errors.Select(e => e.Description));
        await _userManager.AddToRoleAsync(user, Roller.Veteriner);
        vet.UserId = user.Id;
        return null;
    }
}
