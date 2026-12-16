using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/evcil-hayvanlar")]
[Authorize(AuthenticationSchemes = "Identity.Application," + McpAnahtarDogrulayici.SemaAdi, Roles = Roller.Uye)]   // giriş yoksa 401, rol yoksa 403
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAsiServisi _asiServisi;

    public EvcilHayvanlarApiController(ApplicationDbContext context, UserManager<IdentityUser> userManager,
                                       IAsiServisi asiServisi)
    {
        _context = context;
        _userManager = userManager;
        _asiServisi = asiServisi;
    }

    // GET api/evcil-hayvanlar  → sadece kendi hayvanlarım
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        var kullaniciId = _userManager.GetUserId(User)!;
        var liste = await _context.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanDto(e.Id, e.Ad, e.Tur, e.Irk, e.DogumTarihi, e.Kilo))
            .ToListAsync();

        return Ok(liste);
    }

    // GET api/evcil-hayvanlar/1/asilar  → aşı geçmişi ve yaklaşan aşılar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var takvim = await _asiServisi.AsiTakvimiGetirAsync(_userManager.GetUserId(User)!, id);

        if (takvim == null)
            return NotFound(new HataDto("Evcil hayvan bulunamadı."));   // başkasınınsa da 404

        return Ok(takvim);
    }
}
