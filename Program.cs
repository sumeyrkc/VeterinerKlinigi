using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.Mcp;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı bağlantısı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// İş kuralları servisi (MVC, REST API ve MCP aynı servisi kullanır)
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();

// Üyelik sistemi (Identity) + roller
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;   // e-posta onayı istemesin

    // Ödevdeki admin şifresi "sau" olduğu için şifre kurallarını gevşetiyoruz
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
})
.AddRoles<IdentityRole>()                              // rol desteğini aç
.AddEntityFrameworkStores<ApplicationDbContext>();

// API ve MCP isteklerinde giriş sayfasına yönlendirmek yerine 401/403 döndür
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddControllersWithViews(options =>
{
    // .NET'in hazır İngilizce hata mesajlarını Türkçeleştiriyoruz
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı girin.");
    mesajlar.SetValueMustNotBeNullAccessor(deger => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
});

// ---- MCP sunucusu ----
builder.Services.AddHttpContextAccessor();

// MCP anahtarı ile kimlik doğrulama (Authorization: Bearer <anahtar>)
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

// MCP ucuna sadece geçerli anahtarı olan ÜYELER erişebilir
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi)
        .RequireRole(Roller.Uye));
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();   // [McpServerToolType] sınıflarını otomatik bulur

var app = builder.Build();

// Uygulama açılırken rolleri ve admin hesabını oluştur
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
// Uygulama Türkçe kültürüyle çalışsın (ondalık ayırıcı virgül, tarih gün.ay.yıl)
var turkce = new System.Globalization.CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
});
// Identity'nin hazır kayıt sayfasına gelen herkesi kendi kayıt sayfamıza yönlendir
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity/Account/Register"))
    {
        context.Response.Redirect("/Hesap/Kayit");
        return;
    }
    await next();
});
app.UseRouting();

app.UseAuthentication();   // Kimsin? (giriş kontrolü)
app.UseAuthorization();    // Yetkin var mı? (rol kontrolü)

app.MapStaticAssets();

// Admin paneli için "Area" rotası (ileride kullanacağız)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: /mcp (yetkilendirme ile korunuyor)
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

app.Run();