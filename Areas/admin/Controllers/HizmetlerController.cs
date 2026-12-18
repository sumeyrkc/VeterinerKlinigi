using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // liste
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    // ekleme formu
    public IActionResult Create()
    {
        return View();
    }

    // ekleme formu gönderilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return View(hizmet);

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // düzenleme formu
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        return View(hizmet);
    }

    // düzenleme kaydedilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(hizmet);

        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // silme onay sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        return View(hizmet);
    }

    // silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        // randevusu olan hizmet silinmesin
        bool randevusuVar = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
        if (randevusuVar)
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}