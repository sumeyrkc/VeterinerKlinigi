using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = Roller.Veteriner)]   // Sadece veterinerler
public class VeterinerPaneliController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IRandevuServisi _randevuServisi;

    public VeterinerPaneliController(ApplicationDbContext context, UserManager<IdentityUser> userManager,
                                     IRandevuServisi randevuServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Giriş yapan kullanıcının veteriner kaydı
    private async Task<Veteriner?> BenGetir()
    {
        var kullaniciId = KullaniciId;
        return await _context.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
    }

    // READ: sadece KENDİ randevularım (önce bekleyenler)
    public async Task<IActionResult> Index()
    {
        var ben = await BenGetir();
        if (ben == null)
            return NotFound();

        var randevular = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == ben.Id)
            .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
            .ThenByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        ViewBag.VeterinerAdi = ben.AdSoyad;
        return View(randevular);
    }

    // UPDATE: Onayla / Reddet (servis, randevunun bu veterinere ait olduğunu kontrol eder)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum)
    {
        var sonuc = await _randevuServisi.DurumDegistirAsync(id, yeniDurum, KullaniciId, adminMi: false);

        if (sonuc.Basarili)
            TempData["Basari"] = $"Randevu '{yeniDurum.GorunenAd()}' olarak güncellendi.";
        else
            TempData["Hata"] = sonuc.Hata;

        return RedirectToAction(nameof(Index));
    }

    // Muayene notu - GET
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var kullaniciId = KullaniciId;
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.AsiKayitlari)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == kullaniciId);

        if (randevu == null)
            return NotFound();   // başka veterinerin randevusuysa da 404

        return View(randevu);
    }

    // Muayene notu - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(id, KullaniciId, muayeneNotu);

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(MuayeneNotu), new { id });
        }

        TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Index));
    }
}
