using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class MusaitliklerController : Controller
{
    private readonly ApplicationDbContext _context;

    public MusaitliklerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Musaitlikler?veterinerId=1
    public async Task<IActionResult> Index(int veterinerId)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null)
            return NotFound();

        return View(veteriner);
    }

    // POST: yeni müsaitlik ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Musaitlik musaitlik)
    {
        if (!await _context.Veterinerler.AnyAsync(v => v.Id == musaitlik.VeterinerId))
            return NotFound();

        var klinik = await _context.Klinikler.FirstAsync();
        string? hata = null;

        // Kural 1: bitiş, başlangıçtan sonra olmalı
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
        {
            hata = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
        }
        // Kural 2: kliniğin çalışma saatleri içinde olmalı
        else if (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati)
        {
            hata = $"Müsaitlik, kliniğin çalışma saatleri ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}) içinde olmalıdır.";
        }
        // Kural 3: aynı gün içinde başka bir aralıkla çakışmamalı
        else if (await _context.Musaitlikler.AnyAsync(m =>
                     m.VeterinerId == musaitlik.VeterinerId &&
                     m.Gun == musaitlik.Gun &&
                     musaitlik.BaslangicSaati < m.BitisSaati &&
                     m.BaslangicSaati < musaitlik.BitisSaati))
        {
            hata = "Bu gün için çakışan bir müsaitlik aralığı zaten var.";
        }

        if (hata != null)
        {
            TempData["Hata"] = hata;
        }
        else
        {
            _context.Musaitlikler.Add(musaitlik);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Müsaitlik eklendi.";
        }

        return RedirectToAction(nameof(Index), new { veterinerId = musaitlik.VeterinerId });
    }

    // POST: müsaitlik sil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var musaitlik = await _context.Musaitlikler.FindAsync(id);
        if (musaitlik == null)
            return NotFound();

        int veterinerId = musaitlik.VeterinerId;

        _context.Musaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId });
    }
}