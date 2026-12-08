using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BootCamp.HelpDesk.WebApi.Controllers;

[Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PagesController : Controller
{
    [HttpGet("/")]
    public IActionResult Index() => User.IsInRole("Employee") ? RedirectToAction(nameof(MyTickets)) :
        User.IsInRole("Technician") ? RedirectToAction(nameof(Assigned)) : RedirectToAction(nameof(Tickets));

    [HttpGet("/login"), AllowAnonymous]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction(nameof(Index)) : View("~/Views/Auth/Login.cshtml");

    [HttpGet("/tickets"), Authorize(Roles = "Admin")]
    public IActionResult Tickets() => View();

    [HttpGet("/assigned-tickets"), Authorize(Roles = "Technician")]
    public IActionResult Assigned() => View("Tickets");

    [HttpGet("/my-tickets"), Authorize(Roles = "Employee")]
    public IActionResult MyTickets() => View();

    [HttpGet("/technicians"), Authorize(Roles = "Admin")]
    public IActionResult Technicians() => View();

    [HttpGet("/settings"), Authorize(Roles = "Employee,Technician")]
    public IActionResult Settings() => View();

    [HttpGet("/access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = 403;
        return View();
    }
}
