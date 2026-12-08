using System.ComponentModel.DataAnnotations;
using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.Application.Common;

public class PageQuery
{
    [Range(1, 1_000_000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
}

public sealed class TicketQuery : PageQuery
{
    [StringLength(200)] public string? Search { get; set; }
    [EnumDataType(typeof(TicketStatus))] public TicketStatus? Status { get; set; }
    [EnumDataType(typeof(TicketPriority))] public TicketPriority? Priority { get; set; }
    [EnumDataType(typeof(TicketCategory))] public TicketCategory? Category { get; set; }
    [Range(1, int.MaxValue)] public int? AssigneeId { get; set; }
    [Range(1, int.MaxValue)] public int? RequesterId { get; set; }
    [StringLength(100)] public string? Site { get; set; }
}

public sealed record Actor(int Id, UserRole Role);
