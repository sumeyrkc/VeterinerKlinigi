using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    // Identity servisleri Dependency Injection ile otomatik gelir
    public HesapController(UserManager<IdentityUser> userManager,
                           SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // GET: /Hesap/Kayit → boş formu gösterir
    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    // POST: /Hesap/Kayit → form gönderilince çalışır
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        // Sunucu tarafı doğrulama
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);

        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);

            return View(model);
        }

        // Kayıt olan herkes "Uye" rolünü alır
        await _userManager.AddToRoleAsync(kullanici, Roller.Uye);

        // Kayıttan sonra otomatik giriş yap
        await _signInManager.SignInAsync(kullanici, isPersistent: false);

        return RedirectToAction("Index", "Home");
    }
}