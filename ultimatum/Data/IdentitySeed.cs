using Microsoft.AspNetCore.Identity;

namespace ultimatum.Data
{
    /// <summary>
    /// Seeds the "Admin" role and an initial admin user at startup.
    /// The password is never hard-coded: it is read from configuration/environment
    /// (AdminUser:Password or the ADMIN_PASSWORD env var). If none is provided and the
    /// user does not exist yet, a strong temporary password is generated and written
    /// once to the startup log so it can be rotated on first login.
    /// </summary>
    public static class IdentitySeed
    {
        public const string AdminRole = "Admin";

        public static async Task EnsureAdminAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var config = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");

            // 1. Ensure the Admin role exists.
            if (!await roleManager.RoleExistsAsync(AdminRole))
            {
                await roleManager.CreateAsync(new IdentityRole(AdminRole));
                logger.LogInformation("Created role '{Role}'.", AdminRole);
            }

            // 2. Resolve the admin user's email (not a secret) and password (secret).
            var email = config["AdminUser:Email"] ?? "ingrid.julianadlr@gmail.com";
            var configuredPassword = config["AdminUser:Password"]
                ?? Environment.GetEnvironmentVariable("ADMIN_PASSWORD");

            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                var password = string.IsNullOrWhiteSpace(configuredPassword)
                    ? GenerateTemporaryPassword()
                    : configuredPassword;

                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true, // app requires confirmed accounts to sign in
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    logger.LogError("Could not create admin user '{Email}': {Errors}",
                        email, string.Join("; ", result.Errors.Select(e => e.Description)));
                    return;
                }

                await userManager.AddToRoleAsync(user, AdminRole);

                if (string.IsNullOrWhiteSpace(configuredPassword))
                {
                    logger.LogWarning(
                        "Admin user '{Email}' created with a GENERATED temporary password: {Password}\n" +
                        "  -> Log in and change it immediately (Account/Manage/ChangePassword).\n" +
                        "  -> To set your own, define AdminUser:Password or the ADMIN_PASSWORD env var before first run.",
                        email, password);
                }
                else
                {
                    logger.LogInformation("Admin user '{Email}' created from configured password.", email);
                }
            }
            else
            {
                // User already exists (e.g. self-registered before this seeder existed).
                // Make sure it is actually usable as the admin: email confirmed, in the
                // Admin role, and — when a password is configured — matching that password.
                var changed = false;

                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    await userManager.UpdateAsync(user);
                    changed = true;
                }

                if (!await userManager.IsInRoleAsync(user, AdminRole))
                {
                    await userManager.AddToRoleAsync(user, AdminRole);
                    changed = true;
                }

                if (!string.IsNullOrWhiteSpace(configuredPassword)
                    && !await userManager.CheckPasswordAsync(user, configuredPassword))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(user);
                    var reset = await userManager.ResetPasswordAsync(user, token, configuredPassword);
                    if (reset.Succeeded)
                    {
                        logger.LogWarning("Reset existing admin '{Email}' password to the configured ADMIN_PASSWORD.", email);
                        changed = true;
                    }
                    else
                    {
                        logger.LogError("Could not reset admin password for '{Email}': {Errors}",
                            email, string.Join("; ", reset.Errors.Select(e => e.Description)));
                    }
                }

                if (changed)
                    logger.LogInformation("Ensured admin user '{Email}' is confirmed and in role '{Role}'.", email, AdminRole);
            }
        }

        private static string GenerateTemporaryPassword()
        {
            // Guaranteed to satisfy the default Identity policy
            // (upper, lower, digit, non-alphanumeric) plus random entropy.
            return $"Ax9!{Guid.NewGuid():N}{Guid.NewGuid():N}";
        }
    }
}
