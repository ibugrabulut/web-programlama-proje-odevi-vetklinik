using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Tests;

/// <summary>
/// Uygulamayı bellekte, boş bir SQLite veritabanı ile çalıştırır (örnek veriler seed ile gelir).
/// "X-Test-Kullanici" başlığındaki e-posta ile giriş yapılmış gibi davranır.
/// </summary>
public class TestUygulama : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _baglanti = new("DataSource=:memory:");

    public TestUygulama() => _baglanti.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_baglanti));

            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            services.PostConfigure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = "Test";
                o.DefaultChallengeScheme = "Test";
            });
        });
    }

    public HttpClient Istemci(string? email = null)
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (email != null) c.DefaultRequestHeaders.Add("X-Test-Kullanici", email);
        return c;
    }

    public T Kapsam<T>(Func<IServiceProvider, T> islem)
    {
        using var scope = Services.CreateScope();
        return islem(scope.ServiceProvider);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _baglanti.Dispose();
    }
}

static class ServiceCollectionExt
{
    public static void RemoveAll<T>(this IServiceCollection s)
    {
        foreach (var d in s.Where(x => x.ServiceType == typeof(T)).ToList()) s.Remove(d);
    }
}

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UserManager<AppUser> _um;

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e, UserManager<AppUser> um)
        : base(o, l, e) => _um = um;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Kullanici", out var email)) return AuthenticateResult.NoResult();
        var user = await _um.FindByEmailAsync(email!);
        if (user == null) return AuthenticateResult.Fail("yok");
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.UserName!) };
        claims.AddRange((await _um.GetRolesAsync(user)).Select(r => new Claim(ClaimTypes.Role, r)));
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")), "Test"));
    }
}
