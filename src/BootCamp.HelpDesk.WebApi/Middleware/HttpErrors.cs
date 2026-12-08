using Microsoft.AspNetCore.Mvc;

namespace BootCamp.HelpDesk.WebApi.Middleware;

internal static class HttpErrors
{
    public static Task WriteAsync(HttpContext context, int status, CancellationToken ct, string? detail = null)
    {
        context.Response.StatusCode = status;
        var title = status switch
        {
            400 => "درخواست یا توکن امنیتی معتبر نیست.",
            401 => "ابتدا وارد حساب خود شوید.",
            403 => "به این بخش دسترسی ندارید.",
            404 => "اطلاعات درخواستی پیدا نشد.",
            409 => "درخواست با وضعیت فعلی تداخل دارد.",
            429 => "تلاش‌های ورود بیش از حد است. کمی صبر کنید.",
            500 => "خطایی در سامانه رخ داد.",
            _ => "انجام درخواست ممکن نبود."
        };
        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status, Title = title, Detail = detail,
            Extensions = { ["traceId"] = context.TraceIdentifier }
        }, options: null, contentType: "application/problem+json", cancellationToken: ct);
    }
}
