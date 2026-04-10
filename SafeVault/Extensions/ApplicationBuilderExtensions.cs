using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SafeVault.Data;
using SafeVault.Entities;
using SafeVault.Settings;

namespace SafeVault.Extensions;

/// <summary>
/// Extension methods for <see cref="IApplicationBuilder"/>.
/// </summary>
public static class ApplicationBuilderExtensions
{
    extension(IApplicationBuilder app)
    {
        /// <summary>
        /// Initializes the SQLite database by ensuring it exists and creating necessary tables.
        /// </summary>
        /// <returns>The <see cref="IApplicationBuilder"/> instance for chaining.</returns>
        public async Task<IApplicationBuilder> InitializeSqliteDatabaseAsync()
        {
            ArgumentNullException.ThrowIfNull(app);

            using var scope = app.ApplicationServices.CreateScope();
            var initializer = scope.ServiceProvider.GetRequiredService<SqliteDatabaseInitializer>();

            await initializer.EnsureDatabaseAsync();
            await initializer.EnsureTablesAsync();

            return app;
        }

        /// <summary>
        /// Initializes the Identity database by applying migrations, seeding roles,
        /// and creating a default admin user if it doesn't exist.
        /// </summary>
        /// <returns>The <see cref="IApplicationBuilder"/> instance for chaining.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the admin configuration is missing or invalid.
        /// </exception>
        public async Task<IApplicationBuilder> InitializeIdentityDatabaseAsync()
        {
            ArgumentNullException.ThrowIfNull(app);

            using var scope = app.ApplicationServices.CreateScope();
            var services = scope.ServiceProvider;

            var dbContext = services.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.EnsureCreatedAsync();

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Seed application roles
            HashSet<string> roles = ["Admin", "User"];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // Seed the default admin account
            var adminSettings = services.GetRequiredService<IOptions<AdminSettings>>().Value;
            var adminUsername = adminSettings.Username;
            var adminEmail = adminSettings.Email;
            var adminPassword = adminSettings.Password;

            if (await userManager.FindByNameAsync(adminUsername) is null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = adminUsername,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(adminUser, "Admin");
            }

            return app;
        }
    }
}
