using FireGuardIoT.Data;
using FireGuardIoT.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FireGuardIoT.Services;

public static class DatabaseBootstrapper
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        for (var attempt = 1; attempt <= 12; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureCreatedAsync();

                const string roleName = "Administrator";
                var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                if (!await roles.RoleExistsAsync(roleName))
                    await roles.CreateAsync(new IdentityRole(roleName));

                var deviceId = configuration["FireGuard:DeviceId"] ?? "fireguard-uno-01";
                if (!await db.ControlConfigurations.AnyAsync(x => x.DeviceId == deviceId))
                {
                    db.ControlConfigurations.Add(new ControlConfiguration { DeviceId = deviceId });
                    await db.SaveChangesAsync();
                }

                var email = configuration["Admin:Email"];
                var password = configuration["Admin:Password"];
                if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
                {
                    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                    var user = await users.FindByEmailAsync(email);
                    if (user is null)
                    {
                        user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
                        var result = await users.CreateAsync(user, password);
                        if (!result.Succeeded)
                            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
                    }
                    if (!await users.IsInRoleAsync(user, roleName))
                        await users.AddToRoleAsync(user, roleName);
                }
                else
                {
                    logger.LogWarning("No se creó administrador: configure Admin__Email y Admin__Password.");
                }
                return;
            }
            catch (Exception ex) when (attempt < 12)
            {
                logger.LogWarning(ex, "Base de datos aún no disponible. Intento {Attempt}/12", attempt);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }
}
