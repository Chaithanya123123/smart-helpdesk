using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Helpdesk.Infrastructure.Auth;

/// <summary>Uses ASP.NET Core Identity's PBKDF2 hasher without pulling in the full Identity stack.</summary>
public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        ArgumentNullException.ThrowIfNull(user);
        return _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
}
