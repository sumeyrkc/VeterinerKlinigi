using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Mcp;

// MCP ve API için anahtarla giriş
// istekte Authorization: Bearer <anahtar> başlığı olmalı
// veritabanında anahtarın SHA-256 hash'i duruyor (AspNetUserTokens)
public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtari";
    public const string SaglayiciAdi = "MCP";
    public const string TokenAdi = "ApiAnahtari";

    private readonly ApplicationDbContext _context;
    private readonly SignInManager<IdentityUser> _signInManager;

    public McpAnahtarDogrulayici(IOptionsMonitor<AuthenticationSchemeOptions> options,
                                 ILoggerFactory logger, UrlEncoder encoder,
                                 ApplicationDbContext context, SignInManager<IdentityUser> signInManager)
        : base(options, logger, encoder)
    {
        _context = context;
        _signInManager = signInManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();   // anahtar yoksa bu şema karışmıyor

        var anahtar = baslik["Bearer ".Length..].Trim();
        var ozet = Ozetle(anahtar);

        // bu hash'e sahip kullanıcıyı bul
        var token = await _context.UserTokens.FirstOrDefaultAsync(t =>
            t.LoginProvider == SaglayiciAdi && t.Name == TokenAdi && t.Value == ozet);

        if (token == null)
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        var kullanici = await _signInManager.UserManager.FindByIdAsync(token.UserId);
        if (kullanici == null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        // roller de gelsin diye
        var principal = await _signInManager.CreateUserPrincipalAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }

    // anahtarın SHA-256 hash'i
    public static string Ozetle(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}
