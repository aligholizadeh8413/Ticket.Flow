using Ticket.Flow.Application.DTOs;
using Ticket.Flow.Application.Exceptions;
using Ticket.Flow.Application.Interfaces;

namespace Ticket.Flow.Application.Services;

public sealed class AuthService(IUserRepository users, IUserPasswords passwords)
{
    public async Task<UserResponse> LoginAsync(LoginRequest input, CancellationToken ct)
    {
        var user = await users.FindByUsernameAsync(input.Username.Trim().ToLowerInvariant(), ct);
        if (user is null || !passwords.Verify(user, input.Password) || !user.IsActive)
            throw new AppException(ErrorKind.Unauthorized, "نام کاربری یا رمز عبور اشتباه است.");
        return UserResponse.From(user);
    }
}
