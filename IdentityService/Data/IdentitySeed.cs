using IdentityService.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace IdentityService.Data
{
    public static class IdentitySeed
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<IdentityDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            string[] roles = { "Customer", "Seller", "Admin" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(role){Id = Guid.NewGuid()}));
                }
            }
            var email = configuration["Admin:Email"]?.Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new InvalidOperationException( "Не налаштовано електронну пошту адміністратора.");
            }
            var admin = await userManager.FindByEmailAsync(email);
            if (admin == null)
            {
                var password = configuration["Admin:Password"];
                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException("Не налаштовано пароль адміністратора.");
                }
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = "Адміністратор",
                    LastName = "Domix",
                    EmailConfirmed = true,
                    IsActive = true,
                    LockoutEnabled = true
                };
                EnsureSucceeded(await userManager.CreateAsync(admin, password));
                EnsureSucceeded(await userManager.AddToRoleAsync(admin, "Admin"));
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException("Обліковий запис вже існує та не має ролі адміністратора.");
            }
            await transaction.CommitAsync();
        }

        private static void EnsureSucceeded(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}