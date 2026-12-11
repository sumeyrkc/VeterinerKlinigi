using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data;

// Rol adlarını tek yerde tutuyoruz; yazım hatası olmasın diye her yerde bunları kullanacağız
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // 1) Roller yoksa oluştur
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 2) Admin kullanıcısı yoksa oluştur
        const string adminEmail = "b231210013@sakarya.edu.tr";
        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(admin, "sau");
            if (!sonuc.Succeeded)
            {
                throw new Exception("Admin oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }
        }

        // 3) Admin rolünü ata
        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}
