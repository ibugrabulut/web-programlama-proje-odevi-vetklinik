using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Kullanıcı profili ve yapay zekâ asistanı (MCP) erişim anahtarı.</summary>
[Authorize]
public class ProfilController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly McpAnahtarService _anahtarlar;

    public ProfilController(UserManager<AppUser> userManager, McpAnahtarService anahtarlar)
    {
        _userManager = userManager;
        _anahtarlar = anahtarlar;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        ViewBag.Roller = await _userManager.GetRolesAsync(user!);
        ViewBag.Anahtar = await _anahtarlar.MevcutAsync(User.Id());
        ViewBag.YeniAnahtar = TempData["YeniAnahtar"];
        ViewBag.McpUrl = $"{Request.Scheme}://{Request.Host}/mcp";
        return View(user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarUret()
    {
        TempData["YeniAnahtar"] = await _anahtarlar.UretAsync(User.Id());
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        await _anahtarlar.SilAsync(User.Id());
        TempData["Basari"] = "MCP anahtarı iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
}
