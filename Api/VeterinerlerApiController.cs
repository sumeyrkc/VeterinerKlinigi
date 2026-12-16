using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IRandevuServisi _randevuServisi;

    public VeterinerlerApiController(ApplicationDbContext context, IRandevuServisi randevuServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
    }

    // GET api/veterinerler                    → tüm veteriner hekimler
    // GET api/veterinerler?hizmetId=1          → bu hizmeti verenler
    // GET api/veterinerler?uzmanlik=cerrahi    → uzmanlığa göre
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] int? hizmetId, [FromQuery] string? uzmanlik)
    {
        var sorgu = _context.Veterinerler.AsQueryable();

        if (hizmetId != null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanlik.Contains(uzmanlik));

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Uzmanlik,
                                          v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(liste);
    }

    // GET api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var dto = await _context.Veterinerler
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Uzmanlik, v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (dto == null)
            return NotFound(new HataDto("Veteriner bulunamadı."));   // 404

        return Ok(dto);
    }

    // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-18
    // Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatleri
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunHekimler([FromQuery] int? hizmetId, [FromQuery] DateTime? tarih)
    {
        if (hizmetId == null || tarih == null)
            return BadRequest(new HataDto("hizmetId ve tarih parametreleri zorunludur."));   // 400

        if (tarih.Value.Date < DateTime.Today)
            return BadRequest(new HataDto("Geçmiş bir tarih için arama yapılamaz."));

        if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new HataDto("Hizmet bulunamadı."));

        // İş kuralı servisten (MVC sayfasıyla aynı hesap)
        var saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);

        return Ok(saatler.Select(s => new UygunSaatDto(s.VeterinerId, s.VeterinerAdi, s.Baslangic, s.Bitis)).ToList());
    }
}
