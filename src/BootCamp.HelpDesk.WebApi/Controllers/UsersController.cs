using BootCamp.HelpDesk.Application.DTOs;
using BootCamp.HelpDesk.Application.Services;
using BootCamp.HelpDesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BootCamp.HelpDesk.WebApi.Controllers;

[ApiController, Authorize, Route("api/users")]
public sealed class UsersController(UserService users) : ControllerBase
{
    [HttpGet, Authorize(Roles = "Admin")]
    public Task<IReadOnlyList<UserResponse>> List(CancellationToken ct) => users.ListAsync(null, false, ct);

    [HttpGet("{id:int}"), Authorize(Roles = "Admin")]
    public Task<UserResponse> Get(int id, CancellationToken ct) => users.GetAsync(id, ct);

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest input, CancellationToken ct)
    {
        var user = await users.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { user.Id }, user);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public Task<UserResponse> Update(int id, UpdateUserRequest input, CancellationToken ct) =>
        users.UpdateAsync(id, input, ct);

    [HttpGet("technicians"), Authorize(Roles = "Admin")]
    public Task<IReadOnlyList<UserResponse>> Technicians(CancellationToken ct) =>
        users.ListAsync(UserRole.Technician, true, ct);

    [HttpPut("me")]
    public Task<UserResponse> Profile(ProfileRequest input, CancellationToken ct) =>
        users.UpdateProfileAsync(User.Actor().Id, input, ct);

    [HttpPut("me/password")]
    public async Task<IActionResult> Password(ChangePasswordRequest input, CancellationToken ct)
    {
        await users.ChangePasswordAsync(User.Actor().Id, input, ct);
        return NoContent();
    }
}
