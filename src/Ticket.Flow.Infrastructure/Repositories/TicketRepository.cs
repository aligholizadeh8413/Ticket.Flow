using Ticket.Flow.Application.Common;
using Ticket.Flow.Application.DTOs;
using Ticket.Flow.Application.Interfaces;
using Ticket.Flow.Domain.Entities;
using Ticket.Flow.Domain.Enums;
using Ticket.Flow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TicketEntity = Ticket.Flow.Domain.Entities.Ticket;

namespace Ticket.Flow.Infrastructure.Repositories;

public sealed class TicketRepository(HelpDeskDbContext db) : ITicketRepository
{
    public async Task<PagedResult<TicketResponse>> PageAsync(Actor actor, TicketQuery query, CancellationToken ct)
    {
        var source = Visible(actor);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            source = source.Where(x => x.Title.ToLower().Contains(term) || x.Description.ToLower().Contains(term));
        }
        if (query.Status.HasValue) source = source.Where(x => x.Status == query.Status);
        if (query.Priority.HasValue) source = source.Where(x => x.Priority == query.Priority);
        if (query.Category.HasValue) source = source.Where(x => x.Category == query.Category);
        if (query.AssigneeId.HasValue) source = source.Where(x => x.AssigneeId == query.AssigneeId);
        if (query.RequesterId.HasValue) source = source.Where(x => x.RequesterId == query.RequesterId);
        if (!string.IsNullOrWhiteSpace(query.Site))
            source = source.Where(x => x.Requester.Site == query.Site.Trim());

        var count = await source.CountAsync(ct);
        var page = await source.Include(x => x.Requester).Include(x => x.Assignee)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new(page.Select(TicketResponse.From).ToList(), query.Page, query.PageSize, count);
    }

    public async Task<TicketStats> StatsAsync(Actor actor, CancellationToken ct)
    {
        var counts = await Visible(actor).GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(TicketStatus.Open),
            counts.GetValueOrDefault(TicketStatus.InProgress), counts.GetValueOrDefault(TicketStatus.Closed));
    }

    public Task<TicketEntity?> FindAsync(int id, CancellationToken ct) =>
        db.Tickets.Include(x => x.Requester).Include(x => x.Assignee).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> HasActiveAssignmentsAsync(int userId, CancellationToken ct) =>
        db.Tickets.AnyAsync(x => x.AssigneeId == userId && x.Status != TicketStatus.Closed, ct);

    public void Add(TicketEntity ticket) => db.Tickets.Add(ticket);
    public void Remove(TicketEntity ticket) => db.Tickets.Remove(ticket);
    public Task SaveAsync(CancellationToken ct) => db.SaveCheckedAsync(ct);

    private IQueryable<TicketEntity> Visible(Actor actor) => actor.Role switch
    {
        UserRole.Admin => db.Tickets.AsNoTracking(),
        UserRole.Technician => db.Tickets.AsNoTracking().Where(x => x.AssigneeId == actor.Id),
        _ => db.Tickets.AsNoTracking().Where(x => x.RequesterId == actor.Id)
    };
}
