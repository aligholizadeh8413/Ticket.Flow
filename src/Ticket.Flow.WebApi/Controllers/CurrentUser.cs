using System.Security.Claims;
using Ticket.Flow.Application.Common;
using Ticket.Flow.Domain.Enums;

namespace Ticket.Flow.WebApi.Controllers;

internal static class CurrentUser
{
    public static Actor Actor(this ClaimsPrincipal user) =>
        new(int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(user.FindFirstValue(ClaimTypes.Role)!));
}
