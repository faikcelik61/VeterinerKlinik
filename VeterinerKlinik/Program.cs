using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Auth;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

// Sayı ve tarih biçimi her bilgisayarda aynı olsun (ondalık ayırıcı nokta).
// Böylece "350.50" gibi ücretler Türkçe Windows'ta da doğru okunur.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// MVC (Controller + View) servislerini ekle
builder.Services.AddControllersWithViews();

// EF Core + SQLite: bağlantı dizesi appsettings.json içindeki "DefaultConnection"
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity: kullanıcı, rol ve giriş işlemleri
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    // /api adreslerinde giriş sayfasına yönlendirme yerine 401/403 durum kodu dönülsün.
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı: iş kuralları burada. MVC, REST API ve MCP aynı servisleri kullanır.
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();

// MCP: istemci "Authorization: Bearer <token>" başlığıyla gelir, token kullanıcıya çevrilir.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthHandler>(McpTokenAuthHandler.SemaAdi, _ => { });
builder.Services.AddAuthorization(options =>
    options.AddPolicy("McpPolitikasi", policy => policy
        .AddAuthenticationSchemes(McpTokenAuthHandler.SemaAdi)
        .RequireAuthenticatedUser()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<KlinikMcpAraclari>();

var app = builder.Build();

// Migration'ları uygula, rolleri / admini / örnek verileri oluştur
await DbSeeder.SeedAsync(app.Services, app.Configuration);

// HTTP istek hattı (middleware pipeline)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli Area olarak: /Admin/Hizmet, /Admin/Veteriner ...
app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP sunucusu: /mcp adresinde, token ile korunur
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.Run();
