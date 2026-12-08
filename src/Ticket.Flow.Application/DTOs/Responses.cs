using Ticket.Flow.Domain.Entities;
using Ticket.Flow.Domain.Enums;
using TicketEntity = Ticket.Flow.Domain.Entities.Ticket;

namespace Ticket.Flow.Application.DTOs;

public sealed record UserResponse(int Id, string Username, string FullName, UserRole Role, string Site,
    bool IsActive, DateTime CreatedAt)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Username, user.FullName, user.Role, user.Site, user.IsActive, user.CreatedAt);
}

public sealed record TicketPerson(int Id, string FullName, string Site);

public sealed record TicketResponse(int Id, string Title, string Description, TicketStatus Status,
    TicketPriority Priority, TicketCategory Category, TicketPerson Requester, TicketPerson? Assignee,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? ClosedAt, Guid Version)
{
    public static TicketResponse From(TicketEntity ticket) => new(ticket.Id, ticket.Title, ticket.Description,
        ticket.Status, ticket.Priority, ticket.Category, Person(ticket.Requester),
        ticket.Assignee is null ? null : Person(ticket.Assignee), ticket.CreatedAt, ticket.UpdatedAt,
        ticket.ClosedAt, ticket.Version);

    private static TicketPerson Person(User user) => new(user.Id, user.FullName, user.Site);
}

public sealed record TicketStats(int Total, int Open, int InProgress, int Closed);
