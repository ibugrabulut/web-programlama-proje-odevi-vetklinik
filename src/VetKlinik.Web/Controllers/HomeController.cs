using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly VeterinerService _veterinerler;

    public HomeController(AppDbContext db, VeterinerService veterinerler)
    {
        _db = db;
        _veterinerler = veterinerler;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await _db.Klinikler.FirstOrDefaultAsync();
        return View(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Hizmetler() =>
        View(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());

    public async Task<IActionResult> Veterinerler(string? uzmanlik) =>
        View(await _veterinerler.Listele(uzmanlik).Include(v => v.Musaitlikler).ToListAsync());

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    /// <summary>404, 403 gibi durum kodları için kullanıcı dostu sayfa.</summary>
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        ViewBag.Kod = kod;
        return View();
    }
}
