using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Ana sayfa: klinik bilgisi, hizmetler ve hekimler veritabanından gelir
        public async Task<IActionResult> Index()
        {
            ViewBag.Klinik = await _context.Klinikler.FirstOrDefaultAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ucret).ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
