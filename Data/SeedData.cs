using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data;

// rol isimleri, yanlış yazmamak için sabit tuttum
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

        // roller yoksa oluştur
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // admin yoksa oluştur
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

        // admin rolü
        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}
