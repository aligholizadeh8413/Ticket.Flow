using System.Security.Claims;
using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.WebApi.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BootCamp.HelpDesk.WebApi.Security;

public sealed class HelpDeskCookieEvents(IUserRepository users) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
        {
            var user = await users.FindAsync(id, context.HttpContext.RequestAborted);
            if (user is { IsActive: true } && user.Role.ToString() == principal!.FindFirstValue(ClaimTypes.Role))
                return;
        }
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) =>
        context.Request.Path.StartsWithSegments("/api")
            ? HttpErrors.WriteAsync(context.HttpContext, 401, context.HttpContext.RequestAborted)
            : base.RedirectToLogin(context);

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) =>
        context.Request.Path.StartsWithSegments("/api")
            ? HttpErrors.WriteAsync(context.HttpContext, 403, context.HttpContext.RequestAborted)
            : base.RedirectToAccessDenied(context);
}
