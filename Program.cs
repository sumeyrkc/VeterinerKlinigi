using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.Mcp;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// veritabanı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// randevu servisi (MVC, API ve MCP hepsi bunu kullanıyor)
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();

// Identity ve roller
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;   // mail onayı istemesin

    // admin şifresi "sau" olduğu için şifre kurallarını gevşettim
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
})
.AddRoles<IdentityRole>()   // roller
.AddEntityFrameworkStores<ApplicationDbContext>();

// api ve mcp isteklerinde login sayfasına atmasın, 401/403 dönsün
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
    // hata mesajları Türkçe olsun
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı girin.");
    mesajlar.SetValueMustNotBeNullAccessor(deger => "Bu alan zorunludur.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
});

// MCP
builder.Services.AddHttpContextAccessor();

// MCP anahtarı ile giriş (Bearer)
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

// /mcp'ye sadece anahtarı olan üyeler girebilsin
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi)
        .RequireRole(Roller.Uye));
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();   // araç sınıflarını kendisi buluyor

var app = builder.Build();

// uygulama açılınca roller ve admin oluşturuluyor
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
// Türkçe kültür (virgüllü sayılar için)
var turkce = new System.Globalization.CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
});
// Identity'nin kayıt sayfası rol vermediği için kendi sayfama yönlendiriyorum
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

app.UseAuthentication();   // giriş kontrolü
app.UseAuthorization();   // yetki kontrolü

app.MapStaticAssets();

// admin area rotası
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

// MCP endpoint
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

app.Run();