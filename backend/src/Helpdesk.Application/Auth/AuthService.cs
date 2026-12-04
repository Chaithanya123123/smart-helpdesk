using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Auth;

public sealed class AuthService(
    IApplicationDbContext db,
    IPasswordService passwords,
    ITokenService tokens,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        // Self-registration always creates a Customer; only an Admin can promote.
        var user = new User(email, request.DisplayName, UserRole.Customer);
        user.SetPasswordHash(passwords.Hash(user, request.Password));
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

        // Same error for "no such user" and "wrong password" so emails cannot be enumerated.
        if (user is null || !passwords.Verify(user, request.Password))
        {
            throw new UnauthorizedException();
        }

        return CreateResponse(user);
    }

    public async Task<UserDto> GetUserAsync(int id, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException("User", id);
        return ToDto(user);
    }

    internal static UserDto ToDto(User u) => new(u.Id, u.Email, u.DisplayName, u.Role);

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt, ToDto(user));
    }
}
