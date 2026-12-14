using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = Roller.Uye)]   // Sadece üyeler (hayvan sahipleri)
public class EvcilHayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EvcilHayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Giriş yapan kullanıcının Id'si
    private string KullaniciId => _userManager.GetUserId(User)!;

    // YETKİLENDİRME: hayvanı sadece sahibi ise getirir, değilse null döner
    private async Task<EvcilHayvan?> HayvaniGetir(int id)
    {
        var kullaniciId = KullaniciId;
        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);
    }

    // READ: sadece benim hayvanlarım
    public async Task<IActionResult> Index()
    {
        var kullaniciId = KullaniciId;
        var hayvanlar = await _context.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId)
            .Include(e => e.AsiKayitlari)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        return View(hayvanlar);
    }

    // READ: detay (aşı kayıtlarıyla birlikte)
    public async Task<IActionResult> Details(int id)
    {
        var kullaniciId = KullaniciId;
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

        if (hayvan == null)
            return NotFound();   // başkasının hayvanıysa da 404

        return View(hayvan);
    }

    // CREATE - GET
    public IActionResult Create()
    {
        return View();
    }

    // CREATE - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvan hayvan)
    {
        DogumTarihiKontrol(hayvan);

        if (!ModelState.IsValid)
            return View(hayvan);

        hayvan.SahipId = KullaniciId;   // sahibi formdan DEĞİL, oturumdan alıyoruz

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE - GET
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        return View(hayvan);
    }

    // UPDATE - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvan form)
    {
        var hayvan = await HayvaniGetir(id);   // önce sahiplik kontrolü
        if (hayvan == null)
            return NotFound();

        DogumTarihiKontrol(form);

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        // Sadece izin verdiğimiz alanları güncelliyoruz (SahipId değiştirilemez)
        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE - GET
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        return View(hayvan);
    }

    // DELETE - POST
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        // İş kuralı: bekleyen veya onaylı randevusu olan hayvan silinemez
        bool aktifRandevuVar = await _context.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == id &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));

        if (aktifRandevuVar)
        {
            TempData["Hata"] = "Bu hayvanın aktif randevusu olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Özel doğrulama: doğum tarihi gelecekte olamaz
    private void DogumTarihiKontrol(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi),
                "Doğum tarihi ileri bir tarih olamaz.");
        }
    }
}