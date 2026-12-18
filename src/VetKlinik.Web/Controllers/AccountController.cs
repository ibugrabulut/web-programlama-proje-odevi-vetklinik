using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>Üye olma, giriş ve çıkış işlemleri (ASP.NET Core Identity).</summary>
public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Kayit() => View(new KayitViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new AppUser { UserName = model.Email, Email = model.Email, AdSoyad = model.AdSoyad, PhoneNumber = model.Telefon };
        var sonuc = await _userManager.CreateAsync(user, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors)
                ModelState.AddModelError("", e.Code is "DuplicateUserName" or "DuplicateEmail" ? "Bu e-posta ile kayıtlı bir kullanıcı var." : e.Description);
            return View(model);
        }

        // Kayıt olan herkes "Üye" (hayvan sahibi) rolündedir.
        await _userManager.AddToRoleAsync(user, Roller.Uye);
        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Basari"] = "Kaydınız oluşturuldu. Hoş geldiniz!";
        return RedirectToAction("Index", "EvcilHayvan");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new GirisViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (await _userManager.IsInRoleAsync(user!, Roller.Admin)) return RedirectToAction("Index", "Admin");
        if (await _userManager.IsInRoleAsync(user!, Roller.Veteriner)) return RedirectToAction("Index", "VeterinerPanel");
        return RedirectToAction("Index", "EvcilHayvan");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi() => View();
}
