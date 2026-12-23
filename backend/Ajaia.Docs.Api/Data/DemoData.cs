using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ajaia.Docs.Api.Data;

/// <summary>Demo accounts for reviewers. Only runs when SeedDemoData is true.</summary>
public static class DemoData
{
    public const string Password = "Demo@123";

    public static readonly (string Name, string Email)[] Users =
    [
        ("Alex Morgan", "alex@ajaia.demo"),
        ("Sarah Chen", "sarah@ajaia.demo"),
        ("James Wilson", "james@ajaia.demo"),
    ];

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher)
    {
        if (await db.Users.AnyAsync()) return;

        foreach (var (name, email) in Users)
        {
            var user = new User { Name = name, Email = email };
            user.PasswordHash = hasher.HashPassword(user, Password);
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }
}
