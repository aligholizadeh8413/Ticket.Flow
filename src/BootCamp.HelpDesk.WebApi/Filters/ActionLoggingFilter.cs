using Microsoft.AspNetCore.Mvc.Filters;

namespace BootCamp.HelpDesk.WebApi.Filters;

public sealed class ActionLoggingFilter(ILogger<ActionLoggingFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        logger.LogDebug("Executing {Action} for {TraceId}", context.ActionDescriptor.DisplayName,
            context.HttpContext.TraceIdentifier);
        await next();
    }
}
