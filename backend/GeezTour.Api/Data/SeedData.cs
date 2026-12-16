using GeezTour.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
        var dbContext = provider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Database.CanConnectAsync())
        {
            logger.LogWarning("Skipping database migration and seeding because PostgreSQL is unavailable.");
            return;
        }

        await dbContext.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            }
        }

        var configuration = provider.GetRequiredService<IConfiguration>();
        var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@geeztour.et";
        var adminPassword = configuration["SeedAdmin:Password"] ?? "Admin@123456";
        var adminName = configuration["SeedAdmin:FullName"] ?? "Geez Tour Admin";

        var userManager = provider.GetRequiredService<UserManager<AppUser>>();
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = adminName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed admin user: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
        }
    }
}
