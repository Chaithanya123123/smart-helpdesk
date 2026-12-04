using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Auth;
using Helpdesk.Application.Users;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public sealed class UsersController(UserService users) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<UserDto>> List([FromQuery] UserRole? role, CancellationToken ct) => users.ListAsync(role, ct);

    /// <summary>Agents and admins, for the assignment dropdown.</summary>
    [HttpGet("staff")]
    [Authorize(Policy = Policies.Staff)]
    public Task<IReadOnlyList<UserDto>> Staff(CancellationToken ct) => users.ListStaffAsync(ct);

    [HttpPatch("{id:int}/role")]
    [Authorize(Policy = Policies.Admin)]
    public Task<UserDto> ChangeRole(int id, ChangeRoleRequest request, CancellationToken ct) =>
        users.ChangeRoleAsync(id, request, ct);
}
