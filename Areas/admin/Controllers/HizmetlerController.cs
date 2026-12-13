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

    // READ - GET: /Admin/Hizmetler
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .OrderBy(h => h.Ad)          // LINQ: ada göre sırala
            .ToListAsync();

        return View(hizmetler);
    }

    // CREATE - GET: boş formu göster
    public IActionResult Create()
    {
        return View();
    }

    // CREATE - POST: formu kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return View(hizmet);              // hata varsa formu hatalarla geri göster

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();   // veritabanına yaz

        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE - GET: dolu formu göster
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();                // 404

        return View(hizmet);
    }

    // UPDATE - POST: değişiklikleri kaydet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();              // 400

        if (!ModelState.IsValid)
            return View(hizmet);

        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE - GET: "emin misiniz?" sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        return View(hizmet);
    }

    // DELETE - POST: gerçekten sil
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        // İş kuralı: randevusu olan hizmet silinemez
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