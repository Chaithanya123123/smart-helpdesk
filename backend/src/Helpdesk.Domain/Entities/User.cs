using Helpdesk.Domain.Enums;

namespace Helpdesk.Domain.Entities;

public class User
{
    private User() { } // EF Core

    public User(string email, string displayName, UserRole role)
    {
        Email = email.Trim().ToLowerInvariant();
        DisplayName = displayName.Trim();
        Role = role;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public int Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsStaff => Role is UserRole.Agent or UserRole.Admin;

    public void SetPasswordHash(string hash) => PasswordHash = hash;

    public void ChangeRole(UserRole role) => Role = role;
}
