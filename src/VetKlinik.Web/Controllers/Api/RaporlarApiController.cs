using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly RaporService _rapor;
    public RaporlarApiController(RaporService rapor) => _rapor = rapor;

    /// <summary>GET /api/raporlar/hizmet-ciro?baslangic=&amp;bitis= — hizmet türüne göre randevu sayısı ve ciro.</summary>
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis) return BadRequest(new HataDto("Başlangıç tarihi bitişten sonra olamaz."));
        var rapor = await _rapor.HizmetCiroAsync(baslangic, bitis);
        return Ok(rapor.Select(r => new HizmetCiroDto(r.HizmetId, r.Hizmet, r.RandevuSayisi, r.Ciro)).ToList());
    }
}
