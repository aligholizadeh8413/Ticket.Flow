using Ticket.Flow.Application.Interfaces;
using Ticket.Flow.Domain.Entities;
using Ticket.Flow.Infrastructure.Data;
using Ticket.Flow.Infrastructure.Repositories;
using Ticket.Flow.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ticket.Flow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, Func<IServiceProvider, string> connection) => services
        .AddDbContext<HelpDeskDbContext>((provider, options) => options.UseSqlite(connection(provider)))
        .AddScoped<IUserRepository, UserRepository>()
        .AddScoped<ITicketRepository, TicketRepository>()
        .AddScoped<IPasswordHasher<User>, PasswordHasher<User>>()
        .AddScoped<IUserPasswords, UserPasswords>()
        .AddScoped<DatabaseSeeder>();
}
