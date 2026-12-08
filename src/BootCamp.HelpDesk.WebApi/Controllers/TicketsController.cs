using BootCamp.HelpDesk.Application.Common;
using BootCamp.HelpDesk.Application.DTOs;
using BootCamp.HelpDesk.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BootCamp.HelpDesk.WebApi.Controllers;

[ApiController, Authorize, Route("api/tickets")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<TicketResponse>> List([FromQuery] TicketQuery query, CancellationToken ct) =>
        tickets.ListAsync(User.Actor(), query, ct);

    [HttpGet("stats")]
    public Task<TicketStats> Stats(CancellationToken ct) => tickets.StatsAsync(User.Actor(), ct);

    [HttpGet("{id:int}")]
    public Task<TicketResponse> Get(int id, CancellationToken ct) => tickets.GetAsync(User.Actor(), id, ct);

    [HttpPost, Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<TicketResponse>> Create(CreateTicketRequest input, CancellationToken ct)
    {
        var ticket = await tickets.CreateAsync(User.Actor(), input, ct);
        return CreatedAtAction(nameof(Get), new { ticket.Id }, ticket);
    }

    [HttpPut("{id:int}")]
    public Task<TicketResponse> Update(int id, UpdateTicketRequest input, CancellationToken ct) =>
        tickets.UpdateAsync(User.Actor(), id, input, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, [FromQuery] Guid version, CancellationToken ct)
    {
        await tickets.DeleteAsync(User.Actor(), id, version, ct);
        return NoContent();
    }

    [HttpPut("{id:int}/assign"), Authorize(Roles = "Admin")]
    public Task<TicketResponse> Assign(int id, AssignTicketRequest input, CancellationToken ct) =>
        tickets.AssignAsync(User.Actor(), id, input, ct);

    [HttpPut("{id:int}/status"), Authorize(Roles = "Admin,Technician")]
    public Task<TicketResponse> Status(int id, ChangeStatusRequest input, CancellationToken ct) =>
        tickets.ChangeStatusAsync(User.Actor(), id, input, ct);
}
