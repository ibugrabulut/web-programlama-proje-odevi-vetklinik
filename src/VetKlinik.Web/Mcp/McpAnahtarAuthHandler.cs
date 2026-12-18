using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

/// <summary>
/// /mcp ucunu korur: "Authorization: Bearer vk_..." başlığındaki kişisel anahtarı doğrular
/// ve isteği anahtarın sahibi olan kullanıcı adına çalıştırır.
/// </summary>
public class McpAnahtarAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Sema = "McpAnahtar";

    private readonly McpAnahtarService _anahtarlar;
    private readonly UserManager<AppUser> _userManager;

    public McpAnahtarAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        McpAnahtarService anahtarlar, UserManager<AppUser> userManager) : base(options, logger, encoder)
    {
        _anahtarlar = anahtarlar;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.NoResult();

        var userId = await _anahtarlar.DogrulaAsync(baslik["Bearer ".Length..]);
        if (userId == null) return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.UserName!) };
        claims.AddRange((await _userManager.GetRolesAsync(user)).Select(r => new Claim(ClaimTypes.Role, r)));
        var kimlik = new ClaimsIdentity(claims, Sema);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Sema));
    }
}
