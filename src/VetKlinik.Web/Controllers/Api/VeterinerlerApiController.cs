using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerService _veterinerler;
    private readonly RandevuService _randevular;
    private readonly AppDbContext _db;

    public VeterinerlerApiController(VeterinerService veterinerler, RandevuService randevular, AppDbContext db)
    {
        _veterinerler = veterinerler;
        _randevular = randevular;
        _db = db;
    }

    /// <summary>GET /api/veterinerler?uzmanlik=&amp;hizmetId= — veteriner hekimleri listeler (LINQ filtreleme).</summary>
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId)
    {
        var liste = await _veterinerler.Listele(uzmanlik, hizmetId)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Uzmanlik, v.Hizmetler.Select(h => h.Hizmet!.Ad).ToList()))
            .ToListAsync();
        return Ok(liste);
    }

    /// <summary>GET /api/veterinerler/uygun?hizmetId=&amp;tarih= — belirli bir tarihte, seçilen hizmet için boş saati olan hekimler.</summary>
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int hizmetId, string tarih)
    {
        if (!DateOnly.TryParse(tarih, out var gun)) return BadRequest(new HataDto("Tarih yyyy-MM-dd biçiminde olmalıdır."));
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId)) return NotFound(new HataDto("Hizmet bulunamadı."));

        var slotlar = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        var vetler = await _veterinerler.Listele(hizmetId: hizmetId).ToListAsync();

        var sonuc = vetler
            .Select(v => new { v, s = slotlar.Where(x => x.VeterinerId == v.Id).ToList() })
            .Where(x => x.s.Any())
            .Select(x => new UygunHekimDto(x.v.Id, x.v.AdSoyad, x.v.Uzmanlik, x.s.Count, x.s.Min(s => s.Baslangic).ToString("HH:mm")))
            .ToList();
        return Ok(sonuc);
    }
}
