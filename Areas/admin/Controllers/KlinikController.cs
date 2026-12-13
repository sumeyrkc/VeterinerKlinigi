using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Admin/Klinik/Edit
    public async Task<IActionResult> Edit()
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
            return NotFound();

        return View(klinik);
    }

    // POST: /Admin/Klinik/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Klinik klinik)
    {
        // İş kuralı: kapanış saati açılıştan sonra olmalı
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(Klinik.KapanisSaati),
                "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
            return View(klinik);

        _context.Klinikler.Update(klinik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}