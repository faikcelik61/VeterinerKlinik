using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Auth;

// MCP ucunu korumak için özel kimlik doğrulama şeması.
// İstemci her istekte "Authorization: Bearer <token>" başlığını gönderir.
// Token veritabanında hangi kullanıcıya aitse istek o kullanıcı adına yapılmış sayılır;
// böylece MCP araçları sadece o kullanıcının verisini döndürür.
public class McpTokenAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpToken";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _principalFactory;

    public McpTokenAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<ApplicationUser> userManager,
        IUserClaimsPrincipalFactory<ApplicationUser> principalFactory)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
        _principalFactory = principalFactory;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = baslik["Bearer ".Length..].Trim();
        if (token.Length == 0)
            return AuthenticateResult.Fail("Token boş.");

        var kullanici = await _userManager.Users.FirstOrDefaultAsync(u => u.McpToken == token);
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz MCP token.");

        // Kullanıcının rolleri dahil tüm claim'leri Identity'nin kendi fabrikasıyla üretilir.
        var principal = await _principalFactory.CreateAsync(kullanici);
        var kimlik = new ClaimsIdentity(principal.Claims, SemaAdi);
        var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), SemaAdi);
        return AuthenticateResult.Success(bilet);
    }
}
