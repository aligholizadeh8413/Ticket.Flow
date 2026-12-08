using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.Domain.Entities;

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public UserRole Role { get; set; }
    public string Site { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public List<Ticket> RequestedTickets { get; set; } = [];
    public List<Ticket> AssignedTickets { get; set; } = [];
}
