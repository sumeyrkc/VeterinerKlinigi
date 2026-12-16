using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HizmetlerApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET api/hizmetler?maxUcret=1000
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] decimal? maxUcret)
    {
        var sorgu = _context.Hizmetler.AsQueryable();

        if (maxUcret != null)
            sorgu = sorgu.Where(h => h.Ucret <= maxUcret);   // LINQ filtre

        var liste = await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();

        return Ok(liste);   // 200
    }

    // GET api/hizmetler/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var h = await _context.Hizmetler.FindAsync(id);
        if (h == null)
            return NotFound(new HataDto("Hizmet bulunamadı."));   // 404

        return Ok(new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret));
    }
}
