using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerlerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // READ: liste
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)            // ilişkili hizmetleri de getir
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        // Kullanıcı Id → e-posta sözlüğü (listede giriş e-postasını göstermek için)
        ViewBag.Emailler = await _context.Users
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? "");

        return View(veterinerler);
    }

    // CREATE - GET
    public async Task<IActionResult> Create()
    {
        var vm = new VeterinerFormViewModel
        {
            TumHizmetler = await HizmetleriGetir()
        };
        return View(vm);
    }

    // CREATE - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel vm)
    {
        // Yeni veteriner için e-posta ve şifre zorunlu
        if (string.IsNullOrWhiteSpace(vm.Email))
            ModelState.AddModelError(nameof(vm.Email), "Giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(vm.Sifre))
            ModelState.AddModelError(nameof(vm.Sifre), "Şifre zorunludur.");

        // Aynı e-posta ile başka kullanıcı var mı?
        if (!string.IsNullOrWhiteSpace(vm.Email) && await _userManager.FindByEmailAsync(vm.Email) != null)
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");

        if (!ModelState.IsValid)
        {
            vm.TumHizmetler = await HizmetleriGetir();
            return View(vm);
        }

        // 1) Giriş hesabını oluştur
        var kullanici = new IdentityUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            EmailConfirmed = true
        };
        var sonuc = await _userManager.CreateAsync(kullanici, vm.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);

            vm.TumHizmetler = await HizmetleriGetir();
            return View(vm);
        }

        // 2) Veteriner rolünü ver
        await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

        // 3) Veteriner kaydını oluştur ve seçilen hizmetleri bağla
        var veteriner = new Veteriner
        {
            AdSoyad = vm.AdSoyad,
            Uzmanlik = vm.Uzmanlik,
            Telefon = vm.Telefon,
            KullaniciId = kullanici.Id,
            Hizmetler = await _context.Hizmetler
                .Where(h => vm.SeciliHizmetIdleri.Contains(h.Id))
                .ToListAsync()
        };

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE - GET
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        var kullanici = veteriner.KullaniciId == null
            ? null
            : await _userManager.FindByIdAsync(veteriner.KullaniciId);

        var vm = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            Uzmanlik = veteriner.Uzmanlik,
            Telefon = veteriner.Telefon,
            Email = kullanici?.Email,
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            TumHizmetler = await HizmetleriGetir()
        };

        return View(vm);
    }

    // UPDATE - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel vm)
    {
        if (id != vm.Id)
            return BadRequest();

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            vm.TumHizmetler = await HizmetleriGetir();
            return View(vm);
        }

        veteriner.AdSoyad = vm.AdSoyad;
        veteriner.Uzmanlik = vm.Uzmanlik;
        veteriner.Telefon = vm.Telefon;

        // Hizmetleri baştan ayarla: önce hepsini kaldır, sonra seçilenleri ekle
        veteriner.Hizmetler.Clear();
        var seciliHizmetler = await _context.Hizmetler
            .Where(h => vm.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync();
        foreach (var hizmet in seciliHizmetler)
            veteriner.Hizmetler.Add(hizmet);

        await _context.SaveChangesAsync();

        TempData["Basari"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE - GET
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return NotFound();

        return View(veteriner);
    }

    // DELETE - POST
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return NotFound();

        // İş kuralı: randevusu olan veteriner silinemez
        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        // Giriş hesabını da sil
        if (veteriner.KullaniciId != null)
        {
            var kullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici != null)
                await _userManager.DeleteAsync(kullanici);
        }

        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Yardımcı metot: formdaki kutucuklar için tüm hizmetler
    private Task<List<Hizmet>> HizmetleriGetir()
    {
        return _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}