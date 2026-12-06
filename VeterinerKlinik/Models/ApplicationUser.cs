using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

// Identity'nin hazır kullanıcı sınıfını (IdentityUser) genişletiyoruz.
// Email, PasswordHash gibi alanlar IdentityUser'dan gelir.
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    // MCP istemcisinin (Claude Desktop, MCP Inspector) bu kullanıcı adına
    // istek atabilmesi için üretilen kişisel erişim anahtarı.
    [StringLength(100)]
    public string? McpToken { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
