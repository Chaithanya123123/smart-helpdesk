using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Auth;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Users;

public sealed record ChangeRoleRequest(UserRole Role);

public sealed class UserService(IApplicationDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(UserRole? role, CancellationToken ct)
    {
        var users = db.Users.AsNoTracking();
        if (role is { } r)
        {
            users = users.Where(u => u.Role == r);
        }

        return await users
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserDto(u.Id, u.Email, u.DisplayName, u.Role))
            .ToListAsync(ct);
    }

    /// <summary>Agents and admins, for the "assign to" dropdown.</summary>
    public async Task<IReadOnlyList<UserDto>> ListStaffAsync(CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Agent || u.Role == UserRole.Admin)
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserDto(u.Id, u.Email, u.DisplayName, u.Role))
            .ToListAsync(ct);

    public async Task<UserDto> ChangeRoleAsync(int id, ChangeRoleRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Role))
        {
            throw new FluentValidation.ValidationException("Unknown role.");
        }

        if (id == currentUser.Id)
        {
            throw new ConflictException("You cannot change your own role.");
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException("User", id);
        user.ChangeRole(request.Role);
        await db.SaveChangesAsync(ct);
        return AuthService.ToDto(user);
    }
}
