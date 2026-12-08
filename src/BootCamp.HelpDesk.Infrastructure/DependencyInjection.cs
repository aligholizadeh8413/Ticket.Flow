using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.Domain.Entities;
using BootCamp.HelpDesk.Infrastructure.Data;
using BootCamp.HelpDesk.Infrastructure.Repositories;
using BootCamp.HelpDesk.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BootCamp.HelpDesk.Infrastructure;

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
