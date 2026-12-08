using BootCamp.HelpDesk.Application.Exceptions;

namespace BootCamp.HelpDesk.WebApi.Middleware;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted) context.Response.StatusCode = 499;
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var status = exception is AppException expected ? expected.Kind switch
            {
                ErrorKind.Invalid => 400, ErrorKind.Unauthorized => 401, ErrorKind.Forbidden => 403,
                ErrorKind.NotFound => 404, ErrorKind.Conflict => 409, _ => 500
            } : 500;
            if (status == 500)
                logger.LogError("Unhandled {ExceptionType}. Trace {TraceId}", exception.GetType().Name, context.TraceIdentifier);
            context.Response.Clear();
            await HttpErrors.WriteAsync(context, status, context.RequestAborted, status == 500 ? null : exception.Message);
        }
    }
}
