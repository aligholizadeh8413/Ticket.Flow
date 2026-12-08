using Ticket.Flow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Ticket.Flow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<AuthService>()
        .AddScoped<UserService>()
        .AddScoped<TicketService>();
}
