using Ticket.Flow.Application.Common;
using Ticket.Flow.Application.DTOs;
using Ticket.Flow.Application.Exceptions;
using Ticket.Flow.Application.Interfaces;
using Ticket.Flow.Domain.Entities;
using Ticket.Flow.Domain.Enums;
using TicketEntity = Ticket.Flow.Domain.Entities.Ticket;

namespace Ticket.Flow.Application.Services;

public sealed class TicketService(ITicketRepository tickets, IUserRepository users)
{
    public Task<PagedResult<TicketResponse>> ListAsync(Actor actor, TicketQuery query, CancellationToken ct)
    {
        if (actor.Role != UserRole.Admin && (query.RequesterId.HasValue || !string.IsNullOrWhiteSpace(query.Site)))
            throw Forbidden();
        return tickets.PageAsync(actor, query, ct);
    }

    public Task<TicketStats> StatsAsync(Actor actor, CancellationToken ct) => tickets.StatsAsync(actor, ct);

    public async Task<TicketResponse> GetAsync(Actor actor, int id, CancellationToken ct) =>
        TicketResponse.From(await FindAsync(actor, id, ct));

    public async Task<TicketResponse> CreateAsync(Actor actor, CreateTicketRequest input, CancellationToken ct)
    {
        if (actor.Role == UserRole.Technician || (actor.Role == UserRole.Employee && input.RequesterId.HasValue))
            throw Forbidden();
        ValidateEnums(input.Priority, input.Category);
        var requester = await users.FindAsync(input.RequesterId ?? actor.Id, ct);
        if (requester is not { IsActive: true })
            throw new AppException(ErrorKind.Invalid, "درخواست‌دهنده باید کاربر فعال باشد.");
        var now = DateTime.UtcNow;
        var ticket = new TicketEntity
        {
            Title = Text(input.Title, 200), Description = Text(input.Description, 4000), Requester = requester,
            Priority = input.Priority, Category = input.Category, Status = TicketStatus.Open,
            CreatedAt = now, UpdatedAt = now
        };
        tickets.Add(ticket);
        await tickets.SaveAsync(ct);
        return TicketResponse.From(ticket);
    }

    public async Task<TicketResponse> UpdateAsync(Actor actor, int id, UpdateTicketRequest input, CancellationToken ct)
    {
        var ticket = await FindAsync(actor, id, ct);
        if (actor.Role == UserRole.Employee && (input.Priority.HasValue || input.Category.HasValue) ||
            actor.Role == UserRole.Technician && (input.Title is not null || input.Description is not null))
            throw Forbidden();
        if (actor.Role == UserRole.Employee && ticket.Status != TicketStatus.Open)
            throw new AppException(ErrorKind.Conflict, "کارمند فقط می‌تواند تیکت باز را ویرایش کند.");
        CheckVersion(ticket, input.Version);
        ValidateEnums(input.Priority, input.Category);
        if (input.Title is not null) ticket.Title = Text(input.Title, 200);
        if (input.Description is not null) ticket.Description = Text(input.Description, 4000);
        if (input.Priority is { } priority) ticket.Priority = priority;
        if (input.Category is { } category) ticket.Category = category;
        return await SaveAsync(ticket, ct);
    }

    public async Task<TicketResponse> AssignAsync(Actor actor, int id, AssignTicketRequest input, CancellationToken ct)
    {
        if (actor.Role != UserRole.Admin) throw Forbidden();
        var ticket = await FindAsync(actor, id, ct);
        CheckVersion(ticket, input.Version);
        User? assignee = null;
        if (input.AssigneeId is int assigneeId)
        {
            assignee = await users.FindAsync(assigneeId, ct);
            if (assignee is not { IsActive: true, Role: UserRole.Technician })
                throw new AppException(ErrorKind.Invalid, "ارجاع فقط به کارشناس فعال امکان‌پذیر است.");
        }
        if (assignee is null && ticket.Status == TicketStatus.InProgress)
            throw new AppException(ErrorKind.Conflict, "تیکت در حال بررسی باید کارشناس مسئول داشته باشد.");
        ticket.Assignee = assignee;
        ticket.AssigneeId = assignee?.Id;
        return await SaveAsync(ticket, ct);
    }

    public async Task<TicketResponse> ChangeStatusAsync(Actor actor, int id, ChangeStatusRequest input, CancellationToken ct)
    {
        if (actor.Role == UserRole.Employee) throw Forbidden();
        var ticket = await FindAsync(actor, id, ct);
        CheckVersion(ticket, input.Version);
        if (input.Status is not { } status || !Enum.IsDefined(status))
            throw new AppException(ErrorKind.Invalid, "وضعیت معتبر نیست.");
        if (ticket.Status == status) return TicketResponse.From(ticket);
        if (ticket.Status == TicketStatus.Closed && actor.Role != UserRole.Admin) throw Forbidden();
        if (status == TicketStatus.InProgress && ticket.Assignee is not { IsActive: true })
            throw new AppException(ErrorKind.Conflict, "ابتدا تیکت را به کارشناس فعال ارجاع دهید.");
        if (ticket.Status == TicketStatus.Closed && status == TicketStatus.Open && ticket.Assignee is { IsActive: false })
        {
            ticket.Assignee = null;
            ticket.AssigneeId = null;
        }
        ticket.Status = status;
        ticket.ClosedAt = status == TicketStatus.Closed ? DateTime.UtcNow : null;
        return await SaveAsync(ticket, ct);
    }

    public async Task DeleteAsync(Actor actor, int id, Guid version, CancellationToken ct)
    {
        if (actor.Role != UserRole.Admin) throw Forbidden();
        var ticket = await FindAsync(actor, id, ct);
        CheckVersion(ticket, version);
        tickets.Remove(ticket);
        await tickets.SaveAsync(ct);
    }

    private async Task<TicketEntity> FindAsync(Actor actor, int id, CancellationToken ct)
    {
        var ticket = await tickets.FindAsync(id, ct);
        if (ticket is null || actor.Role == UserRole.Employee && ticket.RequesterId != actor.Id ||
            actor.Role == UserRole.Technician && ticket.AssigneeId != actor.Id)
            throw new AppException(ErrorKind.NotFound, "تیکت پیدا نشد.");
        return ticket;
    }

    private async Task<TicketResponse> SaveAsync(TicketEntity ticket, CancellationToken ct)
    {
        ticket.UpdatedAt = DateTime.UtcNow;
        ticket.Version = Guid.NewGuid();
        await tickets.SaveAsync(ct);
        return TicketResponse.From(ticket);
    }

    private static void CheckVersion(TicketEntity ticket, Guid? version)
    {
        if (version is null || version == Guid.Empty)
            throw new AppException(ErrorKind.Invalid, "نسخهٔ تیکت الزامی است.");
        if (ticket.Version != version)
            throw new AppException(ErrorKind.Conflict, "تیکت تغییر کرده است. آخرین نسخه را دریافت کنید.");
    }

    private static string Text(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new AppException(ErrorKind.Invalid, "عنوان یا توضیحات معتبر نیست.");
        return value.Trim();
    }

    private static void ValidateEnums(TicketPriority? priority, TicketCategory? category)
    {
        if (priority is { } p && !Enum.IsDefined(p) || category is { } c && !Enum.IsDefined(c))
            throw new AppException(ErrorKind.Invalid, "اولویت یا دسته‌بندی معتبر نیست.");
    }

    private static AppException Forbidden() => new(ErrorKind.Forbidden, "دسترسی به این عملیات مجاز نیست.");
}
