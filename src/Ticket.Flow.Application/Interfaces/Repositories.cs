using Ticket.Flow.Application.Common;
using Ticket.Flow.Application.DTOs;
using Ticket.Flow.Domain.Entities;
using Ticket.Flow.Domain.Enums;
using TicketEntity = Ticket.Flow.Domain.Entities.Ticket;

namespace Ticket.Flow.Application.Interfaces;

public interface ITicketRepository
{
    Task<PagedResult<TicketResponse>> PageAsync(Actor actor, TicketQuery query, CancellationToken ct);
    Task<TicketStats> StatsAsync(Actor actor, CancellationToken ct);
    Task<TicketEntity?> FindAsync(int id, CancellationToken ct);
    Task<bool> HasActiveAssignmentsAsync(int userId, CancellationToken ct);
    void Add(TicketEntity ticket);
    void Remove(TicketEntity ticket);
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
