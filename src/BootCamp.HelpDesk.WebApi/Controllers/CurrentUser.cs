using System.Security.Claims;
using BootCamp.HelpDesk.Application.Common;
using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.WebApi.Controllers;

internal static class CurrentUser
{
    public static Actor Actor(this ClaimsPrincipal user) =>
        new(int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!), Enum.Parse<UserRole>(user.FindFirstValue(ClaimTypes.Role)!));
}
