using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IRandevuServisi _randevuServisi;

    public RandevularController(ApplicationDbContext context, UserManager<IdentityUser> userManager,
                                IRandevuServisi randevuServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    // READ: tüm randevular, isteğe bağlı durum filtresi (LINQ)
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        if (durum != null)
            sorgu = sorgu.Where(r => r.Durum == durum);

        ViewBag.SeciliDurum = durum;

        var randevular = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }

    // UPDATE: Onayla / Reddet / İptal (kurallar serviste)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, RandevuDurumu? durum)
    {
        var sonuc = await _randevuServisi.DurumDegistirAsync(
            id, yeniDurum, _userManager.GetUserId(User)!, adminMi: true);

        if (sonuc.Basarili)
            TempData["Basari"] = $"Randevu durumu '{yeniDurum.GorunenAd()}' olarak güncellendi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index), new { durum });
    }

    // DELETE - GET
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
            return NotFound();

        return View(randevu);
    }

    // DELETE - POST
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu == null)
            return NotFound();

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}
