using FluentValidation;
using Helpdesk.Application.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Helpdesk.Api.Controllers;

public sealed record TriageRequest(string Title, string Description);

[ApiController]
[Authorize]
[Route("api/ai")]
[Produces("application/json")]
public sealed class AiController(ITicketAssistant assistant) : ControllerBase
{
    /// <summary>Preview the AI's category/priority suggestion while the user is still typing a ticket.</summary>
    [HttpPost("triage")]
    [EnableRateLimiting("ai")]
    public Task<TriageSuggestion> Triage(TriageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) && string.IsNullOrWhiteSpace(request.Description))
        {
            throw new ValidationException("Enter a title or description first.");
        }

        return assistant.TriageAsync(request.Title ?? string.Empty, request.Description ?? string.Empty, ct);
    }
}
