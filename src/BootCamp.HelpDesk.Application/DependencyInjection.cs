using BootCamp.HelpDesk.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BootCamp.HelpDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<AuthService>()
        .AddScoped<UserService>()
        .AddScoped<TicketService>();
}
