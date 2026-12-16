using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class AsiServisi : IAsiServisi
{
    private readonly ApplicationDbContext _context;

    public AsiServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // Tek hayvan (Id ile) – sadece sahibi görebilir
    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(string sahipId, int evcilHayvanId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);

        return hayvan == null ? null : TakvimOlustur(hayvan);
    }

    // Ada göre (MCP: "Pamuk'un aşıları") – sadece kullanıcının kendi hayvanlarında arar
    public async Task<List<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string sahipId, string hayvanAdi)
    {
        var hayvanlar = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .Where(e => e.SahipId == sahipId && e.Ad.Contains(hayvanAdi))
            .ToListAsync();

        return hayvanlar.Select(TakvimOlustur).ToList();
    }

    // LINQ: geçmiş aşılar (yeniden eskiye) ve yaklaşan dozlar (yakından uzağa)
    private static AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
    {
        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => a.ToDto())
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= DateTime.Today)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => a.ToDto())
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }
}
