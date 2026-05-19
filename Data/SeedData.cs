using LibraryMS.Models;
using Microsoft.AspNetCore.Identity;

namespace LibraryMS.Data
{
    /// <summary>
    /// Seeds the three application roles and default privileged accounts
    /// on first startup. Passwords must be changed in production.
    /// </summary>
    public static class SeedData
    {
        // Roles used throughout the app
        public const string RoleSuperAdmin = "SuperAdmin";
        public const string RoleAdmin      = "Admin";
        public const string RoleUser       = "User";

        public static async Task InitializeAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // ── 1. Ensure roles exist ──────────────────────────
            foreach (var role in new[] { RoleSuperAdmin, RoleAdmin, RoleUser })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // ── 2. Default SuperAdmin ─────────────────────────
            await EnsureUserAsync(userManager,
                email:     "superadmin@library.com",
                firstName: "Super",
                lastName:  "Admin",
                password:  "SuperAdmin@123",   // ⚠ Change in production
                role:      RoleSuperAdmin);

            // ── 3. Default Admin ──────────────────────────────
            await EnsureUserAsync(userManager,
                email:     "admin@library.com",
                firstName: "Library",
                lastName:  "Admin",
                password:  "Admin@12345",      // ⚠ Change in production
                role:      RoleAdmin);
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email, string firstName, string lastName,
            string password, string role)
        {
            if (await userManager.FindByEmailAsync(email) != null) return;

            var user = new ApplicationUser
            {
                UserName       = email,
                Email          = email,
                FirstName      = firstName,
                LastName       = lastName,
                EmailConfirmed = true,
                IsActive       = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, role);
        }
    }
}
