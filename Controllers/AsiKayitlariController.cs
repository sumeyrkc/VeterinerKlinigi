using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = Roller.Uye)]   // sadece üyeler girebilir
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AsiKayitlariController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // hayvan bu kullanıcının değilse null
    private async Task<EvcilHayvan?> HayvaniGetir(int hayvanId)
    {
        var kullaniciId = KullaniciId;
        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == hayvanId && e.SahipId == kullaniciId);
    }

    // aşının hayvanı bu kullanıcının değilse null
    private async Task<AsiKaydi?> AsiyiGetir(int id)
    {
        var kullaniciId = KullaniciId;
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == kullaniciId);
    }

    // aşı ekleme formu
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await HayvaniGetir(hayvanId);
        if (hayvan == null)
            return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
    }

    // ekleme formu gönderilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi asi)
    {
        // formdan gelen hayvan id'si bu kullanıcının mı
        var hayvan = await HayvaniGetir(asi.EvcilHayvanId);
        if (hayvan == null)
            return NotFound();

        TarihKontrol(asi);

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    // düzenleme formu
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
            return NotFound();

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    // düzenleme kaydedilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydi form)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
            return NotFound();

        TarihKontrol(form);

        if (!ModelState.IsValid)
        {
            form.Id = id;
            form.EvcilHayvanId = asi.EvcilHayvanId;
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            return View(form);
        }

        // sadece bu alanları güncelliyorum
        asi.AsiAdi = form.AsiAdi;
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;

        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    // silme onay sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
            return NotFound();

        return View(asi);
    }

    // silme işlemi
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
            return NotFound();

        int hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvanId });
    }

    // tarih kontrolleri
    private void TarihKontrol(AsiKaydi asi)
    {
        if (asi.YapildigiTarih.Date > DateTime.Today)
            ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Aşı tarihi ileri bir tarih olamaz.");

        if (asi.SonrakiDozTarihi != null && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
    }
}
