using Ticket.Flow.Application.Interfaces;
using Ticket.Flow.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Ticket.Flow.Infrastructure.Security;

public sealed class UserPasswords(IPasswordHasher<User> hasher) : IUserPasswords
{
    public string Hash(User user, string password) => hasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
