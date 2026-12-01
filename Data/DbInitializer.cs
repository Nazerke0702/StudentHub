using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentHub.Models;

namespace StudentHub.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Student" })
            if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureUserAsync(userManager, "admin@studenthub.kz", "Admin123!", "Admin");
        await EnsureUserAsync(userManager, "student@studenthub.kz", "Student123!", "Student");

        if (await db.Students.AnyAsync()) return;
        db.Students.AddRange(
            S("Айдана", "Серікқызы", "Ақпараттық технологиялар", 2),
            S("Әлихан", "Бекенов", "Бағдарламалық инженерия", 3),
            S("Аружан", "Қасымова", "Дизайн", 1),
            S("Данияр", "Омаров", "Ақпараттық қауіпсіздік", 4),
            S("Жансая", "Нұрланова", "Математика", 2),
            S("Мирас", "Әбілов", "Экономика", 3),
            S("Назерке", "Ахметова", "Ақпараттық технологиялар", 2),
            S("Нұрсұлтан", "Ермеков", "Бағдарламалық инженерия", 1),
            S("Інжу", "Төлегенова", "Дизайн", 4),
            S("Расул", "Мұратов", "Ақпараттық қауіпсіздік", 3),
            S("Сая", "Жақыпова", "Математика", 2),
            S("Темірлан", "Сағындық", "Экономика", 1),
            S("Ақбота", "Иманова", "Ақпараттық технологиялар", 4),
            S("Ерасыл", "Қайратов", "Ақпараттық қауіпсіздік", 2),
            S("Кәусар", "Әлімжанова", "Бағдарламалық инженерия", 3),
            S("Мәдина", "Сапарова", "Ақпараттық технологиялар", 1));
        await db.SaveChangesAsync();
    }

    private static Student S(string firstName, string lastName, string specialty, int course) => new()
    {
        FirstName = firstName, LastName = lastName, Specialty = specialty, Course = course,
        Email = $"student{Guid.NewGuid():N}@studenthub.kz"
    };

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> manager, string email, string password, string role)
    {
        var user = await manager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await manager.CreateAsync(user, password);
            if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if (!await manager.IsInRoleAsync(user, role)) await manager.AddToRoleAsync(user, role);
    }
}
