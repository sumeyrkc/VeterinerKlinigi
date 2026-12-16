using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = "Identity.Application," + McpAnahtarDogrulayici.SemaAdi, Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public RaporlarApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy)
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu([FromQuery] DateTime? baslangic,
                                                                       [FromQuery] DateTime? bitis)
    {
        if (baslangic != null && bitis != null && baslangic > bitis)
            return BadRequest(new HataDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));

        var sorgu = _context.Randevular.AsQueryable();

        if (baslangic != null)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.Date);
        if (bitis != null)
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));

        var rapor = await sorgu
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Ciro: onaylanmış ve tamamlanmış randevuların ücreti
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Onaylandi ? r.Ucret : 0m)))
            .ToListAsync();

        return Ok(rapor.OrderByDescending(r => r.Ciro).ToList());
    }
}
