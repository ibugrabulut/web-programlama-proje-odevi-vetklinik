using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly AppDbContext _db;
    public HizmetlerApiController(AppDbContext db) => _db = db;

    /// <summary>GET /api/hizmetler — tüm hizmetler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele()
    {
        var liste = await _db.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
        return Ok(liste);
    }
}
