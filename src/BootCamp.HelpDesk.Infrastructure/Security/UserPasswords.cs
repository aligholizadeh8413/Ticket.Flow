using BootCamp.HelpDesk.Application.Interfaces;
using BootCamp.HelpDesk.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BootCamp.HelpDesk.Infrastructure.Security;

public sealed class UserPasswords(IPasswordHasher<User> hasher) : IUserPasswords
{
    public string Hash(User user, string password) => hasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
