using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.Domain.Entities;
using BootCamp.HelpDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BootCamp.HelpDesk.Infrastructure.Data;

public sealed class DatabaseSeeder(HelpDeskDbContext db, IUserPasswords passwords)
{
    public async Task InitializeAsync(string? adminPassword, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);
        if (await db.Users.AnyAsync(x => x.Username == "admin", ct)) return;
        if (string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length is < 12 or > 128)
            throw new InvalidOperationException("Set HelpDesk__AdminPassword to a password of 12–128 characters for the first run.");

        var admin = new User
        {
            Username = "admin", FullName = "مدیر سیستم", Role = UserRole.Admin,
            Site = "پشتیبانی", CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = passwords.Hash(admin, adminPassword);
        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);
    }
}
