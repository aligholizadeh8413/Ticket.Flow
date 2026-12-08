using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.Application.DTOs;

public sealed class LoginRequest
{
    [Required, StringLength(40)] public string Username { get; set; } = "";
    [Required, StringLength(128)] public string Password { get; set; } = "";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateTicketRequest
{
    [Required, StringLength(200)] public string Title { get; set; } = "";
    [Required, StringLength(4000)] public string Description { get; set; } = "";
    [EnumDataType(typeof(TicketPriority))] public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    [EnumDataType(typeof(TicketCategory))] public TicketCategory Category { get; set; } = TicketCategory.Other;
    [Range(1, int.MaxValue)] public int? RequesterId { get; set; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateTicketRequest
{
    [StringLength(200)] public string? Title { get; set; }
    [StringLength(4000)] public string? Description { get; set; }
    [EnumDataType(typeof(TicketPriority))] public TicketPriority? Priority { get; set; }
    [EnumDataType(typeof(TicketCategory))] public TicketCategory? Category { get; set; }
    [Required] public Guid? Version { get; set; }
}

public sealed class AssignTicketRequest
{
    [Range(1, int.MaxValue)] public int? AssigneeId { get; set; }
    [Required] public Guid? Version { get; set; }
}

public sealed class ChangeStatusRequest
{
    [Required, EnumDataType(typeof(TicketStatus))] public TicketStatus? Status { get; set; }
    [Required] public Guid? Version { get; set; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProfileRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(100)] public string Site { get; set; } = "";
}

public sealed class CreateUserRequest : ProfileRequest
{
    [Required, StringLength(40, MinimumLength = 3), RegularExpression("^[a-zA-Z0-9._-]+$")]
    public string Username { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; set; } = "";
    [Required, EnumDataType(typeof(UserRole))] public UserRole? Role { get; set; }
}

public sealed class UpdateUserRequest : ProfileRequest
{
    [Required] public bool? IsActive { get; set; }
}

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string NewPassword { get; set; } = "";
}
