using BootCamp.HelpDesk.Application.DTOs;
using BootCamp.HelpDesk.Application.Exceptions;
using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.Domain.Entities;
using BootCamp.HelpDesk.Domain.Enums;

namespace BootCamp.HelpDesk.Application.Services;

public sealed class UserService(IUserRepository users, ITicketRepository tickets, IUserPasswords passwords)
{
    public Task<IReadOnlyList<UserResponse>> ListAsync(UserRole? role, bool activeOnly, CancellationToken ct) =>
        users.ListAsync(role, activeOnly, ct);

    public async Task<UserResponse> GetAsync(int id, CancellationToken ct) =>
        UserResponse.From(await FindAsync(id, ct));

    public async Task<UserResponse> CreateAsync(CreateUserRequest input, CancellationToken ct)
    {
        if (input.Role is not (UserRole.Technician or UserRole.Employee))
            throw new AppException(ErrorKind.Invalid, "فقط حساب کارشناس یا کارمند قابل ایجاد است.");
        var username = input.Username.Trim().ToLowerInvariant();
        if (await users.FindByUsernameAsync(username, ct) is not null)
            throw new AppException(ErrorKind.Conflict, "این نام کاربری قبلاً ثبت شده است.");
        var user = new User { Username = username, Role = input.Role.Value, CreatedAt = DateTime.UtcNow };
        ApplyProfile(user, input);
        user.PasswordHash = passwords.Hash(user, input.Password);
        users.Add(user);
        await users.SaveAsync(ct);
        return UserResponse.From(user);
    }

    public async Task<UserResponse> UpdateAsync(int id, UpdateUserRequest input, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        if (input.IsActive == false && user.IsActive)
        {
            if (user.Role == UserRole.Admin && await users.CountActiveAdminsAsync(ct) <= 1)
                throw new AppException(ErrorKind.Conflict, "آخرین مدیر فعال را نمی‌توان غیرفعال کرد.");
            if (user.Role == UserRole.Technician && await tickets.HasActiveAssignmentsAsync(id, ct))
                throw new AppException(ErrorKind.Conflict, "ابتدا تیکت‌های فعال این کارشناس را منتقل یا ببندید.");
        }
        ApplyProfile(user, input);
        user.IsActive = input.IsActive!.Value;
        await users.SaveAsync(ct);
        return UserResponse.From(user);
    }

    public async Task<UserResponse> UpdateProfileAsync(int id, ProfileRequest input, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        ApplyProfile(user, input);
        await users.SaveAsync(ct);
        return UserResponse.From(user);
    }

    public async Task ChangePasswordAsync(int id, ChangePasswordRequest input, CancellationToken ct)
    {
        var user = await FindAsync(id, ct);
        if (!passwords.Verify(user, input.CurrentPassword))
            throw new AppException(ErrorKind.Invalid, "رمز عبور فعلی درست نیست.");
        user.PasswordHash = passwords.Hash(user, input.NewPassword);
        await users.SaveAsync(ct);
    }

    private async Task<User> FindAsync(int id, CancellationToken ct) =>
        await users.FindAsync(id, ct) ?? throw new AppException(ErrorKind.NotFound, "کاربر پیدا نشد.");

    private static void ApplyProfile(User user, ProfileRequest input)
    {
        user.FullName = input.FullName.Trim();
        user.Site = input.Site.Trim();
    }
}
