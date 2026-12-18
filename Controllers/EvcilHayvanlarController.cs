using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = Roller.Uye)]   // sadece üyeler girebilir
public class EvcilHayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EvcilHayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // giriş yapan kullanıcı
    private string KullaniciId => _userManager.GetUserId(User)!;

    // hayvan giriş yapan kişiye ait değilse null geliyor
    private async Task<EvcilHayvan?> HayvaniGetir(int id)
    {
        var kullaniciId = KullaniciId;
        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);
    }

    // sadece kendi hayvanlarım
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

    // detay, aşılarla birlikte
    public async Task<IActionResult> Details(int id)
    {
        var kullaniciId = KullaniciId;
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == kullaniciId);

        if (hayvan == null)
            return NotFound();   // başkasının hayvanıysa 404

        return View(hayvan);
    }

    // ekleme formu
    public IActionResult Create()
    {
        return View();
    }

    // ekleme formu gönderilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvan hayvan)
    {
        DogumTarihiKontrol(hayvan);

        if (!ModelState.IsValid)
            return View(hayvan);

        hayvan.SahipId = KullaniciId;   // sahibi formdan değil giriş yapan kullanıcıdan alıyorum

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // düzenleme formu
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        return View(hayvan);
    }

    // düzenleme kaydedilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvan form)
    {
        var hayvan = await HayvaniGetir(id);   // önce hayvan bu kullanıcının mı diye bakıyorum
        if (hayvan == null)
            return NotFound();

        DogumTarihiKontrol(form);

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        // sadece bu alanları güncelliyorum, SahipId değişmesin
        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // silme onay sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        return View(hayvan);
    }

    // silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
            return NotFound();

        // aktif randevusu olan hayvan silinmesin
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

    // doğum tarihi ileri bir tarih olamaz
    private void DogumTarihiKontrol(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi),
                "Doğum tarihi ileri bir tarih olamaz.");
        }
    }
}