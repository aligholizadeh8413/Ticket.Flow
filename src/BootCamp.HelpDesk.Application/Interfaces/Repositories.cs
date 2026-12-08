using BootCamp.HelpDesk.Application.Common;
using BootCamp.HelpDesk.Application.DTOs;
using BootCamp.HelpDesk.Domain.Entities;
using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.Application.Interfaces;

public interface ITicketRepository
{
    Task<PagedResult<TicketResponse>> PageAsync(Actor actor, TicketQuery query, CancellationToken ct);
    Task<TicketStats> StatsAsync(Actor actor, CancellationToken ct);
    Task<Ticket?> FindAsync(int id, CancellationToken ct);
    Task<bool> HasActiveAssignmentsAsync(int userId, CancellationToken ct);
    void Add(Ticket ticket);
    void Remove(Ticket ticket);
    Task SaveAsync(CancellationToken ct);
}

public interface IUserRepository
{
    Task<User?> FindAsync(int id, CancellationToken ct);
    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);
    Task<IReadOnlyList<UserResponse>> ListAsync(UserRole? role, bool activeOnly, CancellationToken ct);
    Task<int> CountActiveAdminsAsync(CancellationToken ct);
    void Add(User user);
    Task SaveAsync(CancellationToken ct);
}

public interface IUserPasswords
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
