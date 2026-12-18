using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = Roller.Uye)]   // hayvan sahipleri için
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

    private string KullaniciId => _userManager.GetUserId(User)!;

    // kendi hayvanlarımın randevuları
    public async Task<IActionResult> Index()
    {
        var kullaniciId = KullaniciId;
        var randevular = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }

    // önce hayvan/hizmet/tarih seçiliyor, sonra boş saatler geliyor
    public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId, DateTime? tarih)
    {
        var kullaniciId = KullaniciId;

        var vm = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih ?? DateTime.Today.AddDays(1),
            Hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == kullaniciId)
                .OrderBy(e => e.Ad)
                .Select(e => new SelectListItem(e.Ad + " (" + e.Tur + ")", e.Id.ToString()))
                .ToListAsync(),
            Hizmetler = await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new SelectListItem(h.Ad, h.Id.ToString()))
                .ToListAsync()
        };

        if (evcilHayvanId != null && hizmetId != null && tarih != null)
        {
            // seçilen hayvan bu kullanıcının mı
            if (!await _context.EvcilHayvanlar.AnyAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId))
                return NotFound();

            vm.SeciliHizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (vm.SeciliHizmet == null)
                return NotFound();

            // boş saatleri servis hesaplıyor
            vm.UygunSaatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);

            vm.Veterinerler = await _context.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
        }

        return View(vm);
    }

    // randevu oluşturma
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId, int veterinerId,
                                            DateTime tarih, TimeSpan saat)
    {
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            KullaniciId, evcilHayvanId, hizmetId, veterinerId, tarih.Date + saat);

        if (!sonuc.Basarili)
        {
            // uygun değilse hata mesajını göster
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Create),
                new { evcilHayvanId, hizmetId, tarih = tarih.ToString("yyyy-MM-dd") });
        }

        TempData["Basari"] = "Randevu talebiniz alındı. Durumu: Bekliyor (onay bekleniyor).";
        return RedirectToAction(nameof(Index));
    }

    // randevu iptali
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId);

        if (sonuc.Basarili)
            TempData["Basari"] = "Randevu iptal edildi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }
}
