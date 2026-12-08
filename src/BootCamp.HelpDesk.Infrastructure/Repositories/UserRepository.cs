using BootCamp.HelpDesk.Application.DTOs;
using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.Domain.Entities;
using BootCamp.HelpDesk.Domain.Enums;
using BootCamp.HelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BootCamp.HelpDesk.Infrastructure.Repositories;

public sealed class UserRepository(HelpDeskDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(int id, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(x => x.Username == username, ct);

    public async Task<IReadOnlyList<UserResponse>> ListAsync(UserRole? role, bool activeOnly, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (role.HasValue) query = query.Where(x => x.Role == role);
        if (activeOnly) query = query.Where(x => x.IsActive);
        return await query.OrderBy(x => x.FullName).ThenBy(x => x.Id)
            .Select(x => new UserResponse(x.Id, x.Username, x.FullName, x.Role, x.Site, x.IsActive, x.CreatedAt))
            .ToListAsync(ct);
    }

    public Task<int> CountActiveAdminsAsync(CancellationToken ct) =>
        db.Users.CountAsync(x => x.Role == UserRole.Admin && x.IsActive, ct);

    public void Add(User user) => db.Users.Add(user);
    public Task SaveAsync(CancellationToken ct) => db.SaveCheckedAsync(ct);
}
