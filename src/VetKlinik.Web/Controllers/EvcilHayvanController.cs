using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>Üyenin evcil hayvanları. Her işlemde sahiplik kontrolü yapılır; başkasının hayvanı 404 döner.</summary>
[Authorize]
public class EvcilHayvanController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksFotoBoyut = 2 * 1024 * 1024;
    // Over-posting koruması: formdan yalnızca bu alanlar bağlanır (SahipId, Randevular vb. bağlanmaz).
    private const string FormAlanlari = "Ad,Tur,Irk,DogumTarihi,Kilo";

    private readonly EvcilHayvanService _hayvanlar;
    private readonly AsiService _asilar;
    private readonly RandevuService _randevular;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(EvcilHayvanService hayvanlar, AsiService asilar, RandevuService randevular, IWebHostEnvironment env)
    {
        _hayvanlar = hayvanlar;
        _asilar = asilar;
        _randevular = randevular;
        _env = env;
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index() => View(await _hayvanlar.Listele(User.Id()).ToListAsync());

    /// <summary>Hayvan detayı: bilgiler, aşı takvimi ve muayene geçmişi. Sahibi, Admin ve Veteriner görebilir.</summary>
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, User.Id(), User.TumHayvanlariGorebilir());
        if (hayvan == null) return NotFound();
        ViewBag.Takvim = await _asilar.TakvimAsync(id);
        ViewBag.Randevular = await _randevular.Tumu()
            .Where(r => r.EvcilHayvanId == id)
            .Include(r => r.Hizmet).Include(r => r.Veteriner)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(hayvan);
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Olustur() => View("Form", new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Olustur([Bind(FormAlanlari)] EvcilHayvan hayvan, IFormFile? fotograf)
    {
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        TarihKontrol(hayvan);
        var yol = await FotografKaydet(fotograf);
        if (!ModelState.IsValid) return View("Form", hayvan);

        hayvan.FotografYolu = yol;
        await _hayvanlar.EkleAsync(hayvan, User.Id());
        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, User.Id(), tumunuGorebilir: false);
        return hayvan == null ? NotFound() : View("Form", hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, [Bind(FormAlanlari)] EvcilHayvan form, IFormFile? fotograf)
    {
        form.Id = id;
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        TarihKontrol(form);
        var yol = await FotografKaydet(fotograf);
        if (!ModelState.IsValid) return View("Form", form);

        form.FotografYolu = yol;
        if (!await _hayvanlar.GuncelleAsync(form, User.Id())) return NotFound();
        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, User.Id(), tumunuGorebilir: false);
        return hayvan == null ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Sil"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hayvanlar.SilAsync(id, User.Id());
        if (!sonuc.Basarili && sonuc.Hata == "Evcil hayvan bulunamadı.") return NotFound();
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Detay), new { id });
        }
        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void TarihKontrol(EvcilHayvan h)
    {
        if (h.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }

    /// <summary>İsteğe bağlı fotoğrafı wwwroot/uploads altına kaydeder ve yolunu döner.</summary>
    private async Task<string?> FotografKaydet(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError("fotograf", "Yalnızca JPG, PNG veya WEBP yükleyebilirsiniz.");
            return null;
        }
        if (dosya.Length > MaksFotoBoyut)
        {
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            return null;
        }
        if (!ModelState.IsValid) return null;

        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var ad = $"{Guid.NewGuid():N}{uzanti}";
        await using var akis = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return "/uploads/" + ad;
    }
}
