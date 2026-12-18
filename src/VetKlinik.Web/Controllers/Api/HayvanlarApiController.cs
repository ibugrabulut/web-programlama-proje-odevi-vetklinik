using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize]
public class HayvanlarApiController : ControllerBase
{
    private readonly EvcilHayvanService _hayvanlar;
    private readonly AsiService _asilar;

    public HayvanlarApiController(EvcilHayvanService hayvanlar, AsiService asilar)
    {
        _hayvanlar = hayvanlar;
        _asilar = asilar;
    }

    /// <summary>GET /api/hayvanlar/{id}/asilar — aşı geçmişi ve yaklaşan aşılar. Başkasının hayvanı 404.</summary>
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, User.Id(), User.TumHayvanlariGorebilir());
        if (hayvan == null) return NotFound(new HataDto("Evcil hayvan bulunamadı."));

        var t = await _asilar.TakvimAsync(id);
        return Ok(new AsiTakvimiDto(t.HayvanId, t.HayvanAdi, Liste(t.Gecmis), Liste(t.Yaklasan), Liste(t.Geciken)));
    }

    private static List<AsiDto> Liste(List<AsiKaydi> l) =>
        l.Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi)).ToList();
}
