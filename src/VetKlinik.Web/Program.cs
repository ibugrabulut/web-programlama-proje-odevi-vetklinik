using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using VetKlinik.Web.Mcp;

// Formlardan gelen ondalık sayılar ve tarihler "." ve ISO biçiminde gelir; bu yüzden
// model bağlama kültürden bağımsız yapılır. Ekranda gösterim Bicim sınıfıyla Türkçe yapılır.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        // Ödevde admin şifresi "sau" olarak istendiği için şifre kuralları gevşetildi.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Giris";
    o.AccessDeniedPath = "/Account/ErisimEngellendi";
    // REST API isteklerinde giriş sayfasına yönlendirmek yerine 401/403 döndür.
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddSingleton(TimeProvider.System);

// İş kuralları servis katmanında: MVC, REST API ve MCP aynı servisleri kullanır.
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddScoped<VeterinerService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddScoped<McpAnahtarService>();

// MCP sunucusu: araçlar VetKlinikTools sınıfında, uç /mcp, kişisel anahtar (Bearer) ile korunur.
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarAuthHandler>(McpAnahtarAuthHandler.Sema, null);
builder.Services.AddAuthorization(o => o.AddPolicy("Mcp", p => p
    .AddAuthenticationSchemes(McpAnahtarAuthHandler.Sema)
    .RequireAuthenticatedUser()));
builder.Services.AddMcpServer(o => o.ServerInfo = new() { Name = "VetKlinik", Version = "1.0.0" })
    .WithHttpTransport()
    .WithTools<VetKlinikTools>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational() && db.Database.GetMigrations().Any())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// API dışındaki sayfalarda 404/403 için kullanıcı dostu sayfa göster.
app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    a => a.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.Run();

public partial class Program { }
