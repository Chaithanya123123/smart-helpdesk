using System.Globalization;
using System.Security.Claims;
using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Api.Infrastructure;

/// <summary>Reads the signed-in user from the validated JWT on the current request.</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("No HTTP context.");

    public int Id => int.Parse(
        Principal.FindFirstValue("sub") ?? throw new UnauthorizedAccessException(),
        CultureInfo.InvariantCulture);

    public UserRole Role => Enum.Parse<UserRole>(Principal.FindFirstValue("role") ?? nameof(UserRole.Customer));
}
