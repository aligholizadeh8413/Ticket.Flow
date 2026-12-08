using Ticket.Flow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TicketEntity = Ticket.Flow.Domain.Entities.Ticket;

namespace Ticket.Flow.Infrastructure.Data;

public sealed class HelpDeskDbContext(DbContextOptions<HelpDeskDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TicketEntity> Tickets => Set<TicketEntity>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var utc = new ValueConverter<DateTime, DateTime>(value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        var users = model.Entity<User>();
        users.HasIndex(x => x.Username).IsUnique();
        users.Property(x => x.Username).HasMaxLength(40).UseCollation("NOCASE");
        users.Property(x => x.FullName).HasMaxLength(100);
        users.Property(x => x.Site).HasMaxLength(100);
        users.Property(x => x.Role).HasConversion<string>();
        users.Property(x => x.CreatedAt).HasConversion(utc);

        var tickets = model.Entity<TicketEntity>();
        tickets.ToTable(table => table.HasCheckConstraint("CK_Tickets_Status",
            """("Status" = 'Closed') = ("ClosedAt" IS NOT NULL) AND ("Status" <> 'InProgress' OR "AssigneeId" IS NOT NULL)"""));
        tickets.Property(x => x.Title).HasMaxLength(200);
        tickets.Property(x => x.Description).HasMaxLength(4000);
        tickets.Property(x => x.Status).HasConversion<string>();
        tickets.Property(x => x.Priority).HasConversion<string>();
        tickets.Property(x => x.Category).HasConversion<string>();
        tickets.Property(x => x.CreatedAt).HasConversion(utc);
        tickets.Property(x => x.UpdatedAt).HasConversion(utc);
        tickets.Property(x => x.ClosedAt).HasConversion(utc);
        tickets.Property(x => x.Version).IsConcurrencyToken();

        tickets.HasOne(x => x.Requester).WithMany(x => x.RequestedTickets)
            .HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        tickets.HasOne(x => x.Assignee).WithMany(x => x.AssignedTickets)
            .HasForeignKey(x => x.AssigneeId).OnDelete(DeleteBehavior.Restrict);
    }
}
