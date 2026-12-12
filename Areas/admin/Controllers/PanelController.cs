using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]                       // Bu controller Admin bölümüne ait
[Authorize(Roles = Roller.Admin)]     // Sadece Admin rolü girebilir
public class PanelController : Controller
{
    private readonly ApplicationDbContext _context;

    public PanelController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
        ViewBag.HayvanSayisi = await _context.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevu = await _context.Randevular
            .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

        return View();
    }
}