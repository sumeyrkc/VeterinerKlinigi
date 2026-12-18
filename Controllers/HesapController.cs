using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public HesapController(UserManager<IdentityUser> userManager,
                           SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // kayıt sayfası
    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    // kayıt formu gönderilince
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        // sunucu tarafı kontrol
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

        // kayıt olan herkes Uye rolünde
        await _userManager.AddToRoleAsync(kullanici, Roller.Uye);

        // kayıttan sonra direkt giriş yapsın
        await _signInManager.SignInAsync(kullanici, isPersistent: false);

        return RedirectToAction("Index", "Home");
    }

    // MCP anahtarı sayfası
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> McpAnahtari()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        var mevcut = await _userManager.GetAuthenticationTokenAsync(
            kullanici!, McpAnahtarDogrulayici.SaglayiciAdi, McpAnahtarDogrulayici.TokenAdi);

        ViewBag.AnahtarVar = mevcut != null;
        ViewBag.YeniAnahtar = TempData["YeniAnahtar"] as string;
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    // yeni anahtar, eskisi geçersiz oluyor
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> McpAnahtariOlustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);

        // rastgele anahtar
        var anahtar = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        // veritabanına anahtarın hash'ini kaydediyorum
        await _userManager.SetAuthenticationTokenAsync(kullanici!,
            McpAnahtarDogrulayici.SaglayiciAdi, McpAnahtarDogrulayici.TokenAdi,
            McpAnahtarDogrulayici.Ozetle(anahtar));

        TempData["YeniAnahtar"] = anahtar;   // sadece bir kere gösteriliyor
        return RedirectToAction(nameof(McpAnahtari));
    }
}
