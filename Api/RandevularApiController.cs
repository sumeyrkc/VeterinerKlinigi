using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(AuthenticationSchemes = "Identity.Application," + McpAnahtarDogrulayici.SemaAdi, Roles = Roller.Uye)]
public class RandevularApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IRandevuServisi _randevuServisi;

    public RandevularApiController(ApplicationDbContext context, UserManager<IdentityUser> userManager,
                                   IRandevuServisi randevuServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // GET api/randevular?durum=Bekliyor  → kendi randevularım (isteğe bağlı durum filtresi)
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuDurumu? durum)
    {
        var kullaniciId = KullaniciId;
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        var liste = await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
        return Ok(liste.Select(r => r.ToDto()).ToList());
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var kullaniciId = KullaniciId;
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);

        if (randevu == null)
            return NotFound(new HataDto("Randevu bulunamadı."));

        return Ok(randevu.ToDto());
    }

    // POST api/randevular   → 201 Created veya 400 (nedeni ile)
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        // [ApiController] eksik alanlarda otomatik 400 döner
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            KullaniciId, dto.EvcilHayvanId!.Value, dto.HizmetId!.Value,
            dto.VeterinerId!.Value, dto.Baslangic!.Value);

        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Hata!));   // 400

        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .FirstAsync(r => r.Id == sonuc.Randevu!.Id);

        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, randevu.ToDto());   // 201
    }
}
