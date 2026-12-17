using System.Security.Claims;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Helpers;

public static class KullaniciExtensions
{
    /// <summary>Giriş yapan kullanıcının Id'si.</summary>
    public static string Id(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>Admin ve Veteriner tüm hayvanların kayıtlarını görebilir; Üye yalnızca kendininkileri.</summary>
    public static bool TumHayvanlariGorebilir(this ClaimsPrincipal user) =>
        user.IsInRole(Roller.Admin) || user.IsInRole(Roller.Veteriner);
}
