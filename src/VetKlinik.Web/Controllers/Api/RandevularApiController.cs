using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/randevular")]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuService _randevular;
    private readonly AppDbContext _db;

    public RandevularApiController(RandevuService randevular, AppDbContext db)
    {
        _randevular = randevular;
        _db = db;
    }

    /// <summary>GET /api/randevular/uygun-saatler?hizmetId=&amp;tarih=&amp;veterinerId= — o gün boş olan hekim ve saatler.</summary>
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunSlotDto>>> UygunSaatler(int hizmetId, string tarih, int? veterinerId)
    {
        if (!DateOnly.TryParse(tarih, out var gun)) return BadRequest(new HataDto("Tarih yyyy-MM-dd biçiminde olmalıdır."));
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId)) return NotFound(new HataDto("Hizmet bulunamadı."));

        var slotlar = await _randevular.UygunSaatlerAsync(hizmetId, gun, veterinerId);
        return Ok(slotlar.Select(s => new UygunSlotDto(s.VeterinerId, s.VeterinerAd, s.Baslangic)).ToList());
    }

    /// <summary>GET /api/randevular — giriş yapan üyenin randevuları.</summary>
    [HttpGet, Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<List<RandevuDto>>> Listele()
    {
        var liste = await Sorgu(_randevular.SahibinRandevulari(User.Id()))
            .OrderByDescending(r => r.Baslangic).ToListAsync();
        return Ok(liste.Select(Dto).ToList());
    }

    /// <summary>GET /api/randevular/{id} — üyenin tek randevusu (başkasınınki 404).</summary>
    [HttpGet("{id:int}"), Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await Sorgu(_randevular.SahibinRandevulari(User.Id())).FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? NotFound(new HataDto("Randevu bulunamadı.")) : Ok(Dto(r));
    }

    /// <summary>POST /api/randevular — "Bekliyor" durumunda randevu oluşturur. 201 veya 400 (neden ile).</summary>
    [HttpPost, Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
    {
        var sonuc = await _randevular.OlusturAsync(User.Id(), dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value);
        if (!sonuc.Basarili) return BadRequest(new HataDto(sonuc.Hata!));

        var r = await Sorgu(_randevular.Tumu()).FirstAsync(x => x.Id == sonuc.Deger!.Id);
        return CreatedAtAction(nameof(Getir), new { id = r.Id }, Dto(r));
    }

    private static IQueryable<Randevu> Sorgu(IQueryable<Randevu> q) =>
        q.Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner);

    public static RandevuDto Dto(Randevu r) => new(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
        r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum.ToString(), r.MuayeneNotu);
}
