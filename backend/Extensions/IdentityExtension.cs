using Entities;
using Microsoft.AspNetCore.Identity;
using Shared;
using Microsoft.Extensions.Logging;

namespace backend.Extensions;

public static class IdentityExtensions
{
    public static IServiceCollection AddIdentityConfig(this IServiceCollection services)
    {
        services.AddIdentityCore<IdentityUser>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireNonAlphanumeric = true;
        })
        .AddRoles<IdentityRole>()
        .AddSignInManager()
        .AddEntityFrameworkStores<AppDB>()
        .AddDefaultTokenProviders();

        return services;
    }

    public static async Task SeedRolesAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { Role.Admin.ToString(), Role.User.ToString() })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    public static async Task SeedAdminAsync(this IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var adminFromEnv = config.GetValue("Seed:AdminFromEnv", false);
        if (!adminFromEnv)
        {
            logger.LogInformation("Admin account seed skipped: Seed:AdminFromEnv / Seed__AdminFromEnv is false.");
            return;
        }

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        var adminRole = Role.Admin.ToString();

        // Ensure roles exist
        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            await SeedRolesAsync(services);
        }

        // Get robot credentials from configuration
        var robotEmail = config["Admin:Email"];
        var robotUserName = config["Admin:Username"];
        var robotPassword = config["Admin:Password"];

        if (string.IsNullOrEmpty(robotEmail) || string.IsNullOrEmpty(robotUserName) || string.IsNullOrEmpty(robotPassword))
        {
            logger.LogWarning("Admin robot credentials are not fully configured. Skipping admin robot seeding.");
            return;
        }

        var user = await userManager.FindByNameAsync(robotUserName);
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = robotUserName,
                Email = robotEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, robotPassword);
            if (!result.Succeeded)
            {
                logger.LogError("Cannot create robot account: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }

            logger.LogInformation("Admin robot account created successfully.");
        }

        if (!await userManager.IsInRoleAsync(user, adminRole))
        {
            await userManager.AddToRoleAsync(user, adminRole);
            logger.LogInformation("Admin robot added to Admin role.");
        }
    }
}