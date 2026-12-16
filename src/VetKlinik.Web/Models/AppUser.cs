using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models;

/// <summary>Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).</summary>
public class AppUser : IdentityUser
{
    public string AdSoyad { get; set; } = "";
}
