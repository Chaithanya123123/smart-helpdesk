using Helpdesk.Api.Infrastructure;
using Helpdesk.Application.Ai;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
[Produces("application/json")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    /// <summary>Search tickets with filters, sorting and paging. Customers only see their own tickets.</summary>
    [HttpGet]
    public Task<PagedResult<TicketSummaryDto>> Search([FromQuery] TicketQuery query, CancellationToken ct) =>
        tickets.SearchAsync(query, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<TicketDetailDto> Get(int id, CancellationToken ct) => tickets.GetAsync(id, ct);

    /// <summary>Create a ticket. Missing category/priority are filled in by the AI assistant.</summary>
    [HttpPost]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDetailDto>> Create(CreateTicketRequest request, CancellationToken ct)
    {
        var created = await tickets.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public Task<TicketDetailDto> Update(int id, UpdateTicketRequest request, CancellationToken ct) =>
        tickets.UpdateAsync(id, request, ct);

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public Task<TicketDetailDto> ChangeStatus(int id, ChangeStatusRequest request, CancellationToken ct) =>
        tickets.ChangeStatusAsync(id, request, ct);

    [HttpPatch("{id:int}/assign")]
    [Authorize(Policy = Policies.Staff)]
    public Task<TicketDetailDto> Assign(int id, AssignTicketRequest request, CancellationToken ct) =>
        tickets.AssignAsync(id, request, ct);

    [HttpPost("{id:int}/comments")]
    [ProducesResponseType<CommentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CommentDto>> AddComment(int id, AddCommentRequest request, CancellationToken ct)
    {
        var comment = await tickets.AddCommentAsync(id, request, ct);
        return CreatedAtAction(nameof(Get), new { id }, comment);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await tickets.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Resolved tickets that look like this one (keyword similarity).</summary>
    [HttpGet("{id:int}/similar")]
    [Authorize(Policy = Policies.Staff)]
    public Task<IReadOnlyList<SimilarTicketDto>> Similar(int id, CancellationToken ct) =>
        tickets.FindSimilarAsync(id, 5, ct);

    /// <summary>AI-drafted reply for the agent to review and edit before sending.</summary>
    [HttpPost("{id:int}/suggest-reply")]
    [Authorize(Policy = Policies.Staff)]
    public Task<DraftReply> SuggestReply(int id, CancellationToken ct) => tickets.SuggestReplyAsync(id, ct);
}
