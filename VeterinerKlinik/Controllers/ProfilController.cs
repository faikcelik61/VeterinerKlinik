using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

// Kullanıcının profil sayfası ve MCP erişim anahtarı (token) yönetimi.
[Authorize]
public class ProfilController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfilController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        ViewBag.Roller = await _userManager.GetRolesAsync(kullanici);
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View(kullanici);
    }

    // Yeni MCP token üretir. Eski token geçersiz olur.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TokenUret()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        // Kriptografik olarak güvenli 32 baytlık rastgele değer
        kullanici.McpToken = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        await _userManager.UpdateAsync(kullanici);

        TempData["Basari"] = "Yeni MCP token üretildi. Eski token artık çalışmaz.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TokenSil()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge();

        kullanici.McpToken = null;
        await _userManager.UpdateAsync(kullanici);

        TempData["Basari"] = "MCP token silindi.";
        return RedirectToAction(nameof(Index));
    }
}
