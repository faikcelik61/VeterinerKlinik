using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: giriş yapmış üyenin hayvanları. Başkasının hayvanı istenirse 404 döner.
[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanlarController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAsiService _asiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public EvcilHayvanlarController(AppDbContext db, IAsiService asiService, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _asiService = asiService;
        _userManager = userManager;
    }

    // GET api/evcilhayvanlar
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> GetAll()
    {
        var kullaniciId = _userManager.GetUserId(User);
        var liste = await _db.EvcilHayvanlar.AsNoTracking()
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanDto(e.Id, e.Ad, e.Tur, e.Irk, e.DogumTarihi, e.Kilo))
            .ToListAsync();
        return Ok(liste);
    }

    // GET api/evcilhayvanlar/3/asilar  -> aşı geçmişi + yaklaşan aşılar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await _asiService.AsiTakvimiGetirAsync(id, _userManager.GetUserId(User)!);
        if (takvim == null) return NotFound(new HataDto("Evcil hayvan bulunamadı."));

        static AsiDto Donustur(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

        return Ok(new AsiTakvimiDto(
            takvim.EvcilHayvanId,
            takvim.HayvanAdi,
            takvim.Gecmis.Select(Donustur).ToList(),
            takvim.Yaklasan.Select(Donustur).ToList(),
            takvim.Geciken.Select(Donustur).ToList()));
    }
}
