using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using BootCamp.HelpDesk.Application;
using BootCamp.HelpDesk.Infrastructure;
using BootCamp.HelpDesk.Infrastructure.Data;
using BootCamp.HelpDesk.WebApi.Filters;
using BootCamp.HelpDesk.WebApi.Middleware;
using BootCamp.HelpDesk.WebApi.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connection = configuration.GetConnectionString("HelpDesk");
    if (!string.IsNullOrWhiteSpace(connection)) return connection;

    var environment = services.GetRequiredService<IHostEnvironment>();
    var directory = Path.Combine(environment.ContentRootPath, "App_Data");
    Directory.CreateDirectory(directory);
    return new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(directory, "helpdesk.db"), ForeignKeys = true
    }.ToString();
});
builder.Services.AddScoped<HelpDeskCookieEvents>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.Cookie.Name = "HelpDesk.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = false;
    options.EventsType = typeof(HelpDeskCookieEvents);
});
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "HelpDesk.Antiforgery";
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
    options.OnRejected = (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        return new ValueTask(HttpErrors.WriteAsync(context.HttpContext, 429, ct));
    };
});
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ActionLoggingFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
}).AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressMapClientErrors = true;
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        new ValidationProblemDetails(context.ModelState.Where(x => x.Value!.Errors.Count > 0)
            .ToDictionary(x => x.Key, _ => new[] { "مقدار این فیلد معتبر نیست." }))
        {
            Status = 400, Title = "اطلاعات ورودی معتبر نیست.",
            Extensions = { ["traceId"] = context.HttpContext.TraceIdentifier }
        });
});

var app = builder.Build();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseStatusCodePages(context => HttpErrors.WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode,
    context.HttpContext.RequestAborted));
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.EnvironmentName != "DesignTime")
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>()
        .InitializeAsync(app.Configuration["HelpDesk:AdminPassword"]);
}
await app.RunAsync();

public partial class Program { }
