using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Data;

// Dane startowe: role, konta testowe i terminy - uruchamiane przy każdym starcie aplikacji
public static class SeedData
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

        // 1. Zastosuj migracje (tworzy bazę, jeśli jej nie ma - np. po sklonowaniu z GitHuba)
        await db.Database.MigrateAsync();

        // 2. Role
        foreach (var role in new[] { AdminRole, UserRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 3. Konta testowe
        await CreateUserAsync(userManager, "admin@korty.pl", "Admin123!", AdminRole);
        await CreateUserAsync(userManager, "jan@korty.pl", "User123!", UserRole);

        // 4. Terminy na 7 dni do przodu (tylko jeśli tabela jest pusta)
        if (!await db.TimeSlots.AnyAsync())
        {
            var courts = await db.Services.ToListAsync();
            int[] hours = { 9, 11, 13, 15, 17, 19 };

            for (int day = 1; day <= 7; day++)
            {
                var date = DateTime.Today.AddDays(day);
                foreach (var court in courts)
                {
                    foreach (var hour in hours)
                    {
                        db.TimeSlots.Add(new TimeSlot
                        {
                            ServiceId = court.Id,
                            Start = date.AddHours(hour),
                            End = date.AddHours(hour + 1)
                        });
                    }
                }
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task CreateUserAsync(UserManager<IdentityUser> userManager,
        string email, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            await userManager.CreateAsync(user, password);
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
    }
}