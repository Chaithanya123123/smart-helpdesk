using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Abstractions;

/// <summary>
/// The application layer talks to EF Core through this interface, so services can be
/// unit tested against an in-memory SQLite context and Infrastructure owns the real one.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<Comment> Comments { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>The signed-in user, read from the JWT by the API layer.</summary>
public interface ICurrentUser
{
    int Id { get; }
    UserRole Role { get; }
    bool IsStaff => Role is UserRole.Agent or UserRole.Admin;
}

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(User user);
}
