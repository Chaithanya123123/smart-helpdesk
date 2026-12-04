using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Ai;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Tickets;

public sealed class TicketService(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    ITicketAssistant assistant,
    IValidator<CreateTicketRequest> createValidator,
    IValidator<UpdateTicketRequest> updateValidator,
    IValidator<AddCommentRequest> commentValidator,
    IValidator<TicketQuery> queryValidator)
{
    public async Task<PagedResult<TicketSummaryDto>> SearchAsync(TicketQuery query, CancellationToken ct)
    {
        await queryValidator.ValidateAndThrowAsync(query, ct);

        var tickets = VisibleTickets().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            // ToLower() on both sides translates to LOWER() in SQL, so search is
            // case-insensitive on both SQLite and PostgreSQL.
#pragma warning disable CA1304, CA1311, CA1862 // must stay translatable to SQL
            tickets = int.TryParse(term, out var id)
                ? tickets.Where(t => t.Id == id || t.Title.ToLower().Contains(term))
                : tickets.Where(t => t.Title.ToLower().Contains(term) || t.Description.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (query.Status is { } status)
        {
            tickets = tickets.Where(t => t.Status == status);
        }

        if (query.Priority is { } priority)
        {
            tickets = tickets.Where(t => t.Priority == priority);
        }

        if (query.Category is { } category)
        {
            tickets = tickets.Where(t => t.Category == category);
        }

        if (query.AssignedToId is { } assignee)
        {
            tickets = tickets.Where(t => t.AssignedToId == assignee);
        }

        if (query.Mine)
        {
            var me = currentUser.Id;
            tickets = currentUser.IsStaff
                ? tickets.Where(t => t.AssignedToId == me)
                : tickets.Where(t => t.CreatedById == me);
        }

        tickets = (query.SortBy.ToUpperInvariant(), query.Descending) switch
        {
            ("CREATEDAT", true) => tickets.OrderByDescending(t => t.CreatedAt),
            ("CREATEDAT", false) => tickets.OrderBy(t => t.CreatedAt),
            ("PRIORITY", true) => tickets.OrderByDescending(t => t.Priority).ThenByDescending(t => t.UpdatedAt),
            ("PRIORITY", false) => tickets.OrderBy(t => t.Priority).ThenByDescending(t => t.UpdatedAt),
            ("STATUS", true) => tickets.OrderByDescending(t => t.Status).ThenByDescending(t => t.UpdatedAt),
            ("STATUS", false) => tickets.OrderBy(t => t.Status).ThenByDescending(t => t.UpdatedAt),
            ("TITLE", true) => tickets.OrderByDescending(t => t.Title),
            ("TITLE", false) => tickets.OrderBy(t => t.Title),
            (_, false) => tickets.OrderBy(t => t.UpdatedAt),
            _ => tickets.OrderByDescending(t => t.UpdatedAt),
        };

        var total = await tickets.CountAsync(ct);
        var items = await tickets
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TicketSummaryDto(
                t.Id,
                t.Title,
                t.Status,
                t.Priority,
                t.Category,
                new PersonDto(t.CreatedById, t.CreatedBy!.DisplayName),
                t.AssignedToId == null ? null : new PersonDto(t.AssignedToId.Value, t.AssignedTo!.DisplayName),
                t.CreatedAt,
                t.UpdatedAt,
                t.Comments.Count))
            .ToListAsync(ct);

        return new PagedResult<TicketSummaryDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<TicketDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var ticket = await LoadTicketAsync(id, ct, includeComments: true);
        return ToDetail(ticket);
    }

    public async Task<TicketDetailDto> CreateAsync(CreateTicketRequest request, CancellationToken ct)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var ticket = new Ticket(
            request.Title,
            request.Description,
            request.Category ?? TicketCategory.Other,
            request.Priority ?? TicketPriority.Medium,
            currentUser.Id);

        // Ask the assistant to triage. If the user left category or priority empty we use
        // the suggestion; the summary is stored either way to help agents skim the queue.
        var suggestion = await assistant.TriageAsync(request.Title, request.Description, ct);
        if (request.Category is null || request.Priority is null)
        {
            ticket.ApplyAiTriage(
                request.Category ?? suggestion.Category,
                request.Priority ?? suggestion.Priority,
                suggestion.Summary);
        }
        else
        {
            ticket.ApplyAiTriage(request.Category.Value, request.Priority.Value, suggestion.Summary);
        }

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);

        return await GetAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailDto> UpdateAsync(int id, UpdateTicketRequest request, CancellationToken ct)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var ticket = await LoadTicketAsync(id, ct);

        if (!currentUser.IsStaff && ticket.Status != TicketStatus.Open)
        {
            throw new ForbiddenException("Customers can only edit tickets that are still open.");
        }

        ticket.UpdateDetails(request.Title, request.Description, request.Category, request.Priority);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(int id, ChangeStatusRequest request, CancellationToken ct)
    {
        var ticket = await LoadTicketAsync(id, ct);

        // Customers may only close their own ticket; everything else is staff work.
        if (!currentUser.IsStaff && request.Status != TicketStatus.Closed)
        {
            throw new ForbiddenException("Only agents can change a ticket's status.");
        }

        ticket.ChangeStatus(request.Status);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<TicketDetailDto> AssignAsync(int id, AssignTicketRequest request, CancellationToken ct)
    {
        EnsureStaff();
        var ticket = await LoadTicketAsync(id, ct);

        if (request.AgentId is null)
        {
            ticket.Unassign();
        }
        else
        {
            var agent = await db.Users.SingleOrDefaultAsync(u => u.Id == request.AgentId, ct)
                ?? throw new NotFoundException("User", request.AgentId);
            ticket.AssignTo(agent);
        }

        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<CommentDto> AddCommentAsync(int id, AddCommentRequest request, CancellationToken ct)
    {
        await commentValidator.ValidateAndThrowAsync(request, ct);
        var ticket = await LoadTicketAsync(id, ct);
        var author = await db.Users.SingleAsync(u => u.Id == currentUser.Id, ct);

        var comment = ticket.AddComment(author, request.Body, request.IsInternal);
        await db.SaveChangesAsync(ct);

        return new CommentDto(comment.Id, new PersonDto(author.Id, author.DisplayName), comment.Body, comment.IsInternal, comment.CreatedAt);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        if (currentUser.Role != UserRole.Admin)
        {
            throw new ForbiddenException("Only admins can delete tickets.");
        }

        var ticket = await db.Tickets.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Ticket", id);
        db.Tickets.Remove(ticket);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Resolved or closed tickets whose wording overlaps with this one.</summary>
    public async Task<IReadOnlyList<SimilarTicketDto>> FindSimilarAsync(int id, int take, CancellationToken ct)
    {
        EnsureStaff();
        var ticket = await LoadTicketAsync(id, ct);
        var target = TextSimilarity.Tokenize($"{ticket.Title} {ticket.Description}");

        // Score in memory over the most recent resolved tickets.
        var candidates = await db.Tickets.AsNoTracking()
            .Where(t => t.Id != id && (t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed))
            .OrderByDescending(t => t.Id)
            .Take(500)
            .Select(t => new { t.Id, t.Title, t.Description, t.Status })
            .ToListAsync(ct);

        return candidates
            .Select(c => new SimilarTicketDto(
                c.Id,
                c.Title,
                c.Status,
                Math.Round(TextSimilarity.Jaccard(target, TextSimilarity.Tokenize($"{c.Title} {c.Description}")), 3)))
            .Where(s => s.Score > 0.05)
            .OrderByDescending(s => s.Score)
            .Take(take)
            .ToList();
    }

    public async Task<DraftReply> SuggestReplyAsync(int id, CancellationToken ct)
    {
        EnsureStaff();
        var ticket = await LoadTicketAsync(id, ct, includeComments: true);
        var similar = await FindSimilarAsync(id, 3, ct);

        var conversation = ticket.Comments
            .OrderBy(c => c.CreatedAt)
            .Select(c => $"{(c.Author?.IsStaff == true ? "Agent" : "Customer")}: {c.Body}")
            .ToList();

        return await assistant.DraftReplyAsync(
            new ReplyContext(ticket.Title, ticket.Description, ticket.Category, conversation, [.. similar.Select(s => s.Title)]),
            ct);
    }

    private IQueryable<Ticket> VisibleTickets() =>
        currentUser.IsStaff
            ? db.Tickets
            : db.Tickets.Where(t => t.CreatedById == currentUser.Id);

    private async Task<Ticket> LoadTicketAsync(int id, CancellationToken ct, bool includeComments = false)
    {
        IQueryable<Ticket> query = db.Tickets.Include(t => t.CreatedBy).Include(t => t.AssignedTo);
        if (includeComments)
        {
            query = query.Include(t => t.Comments).ThenInclude(c => c.Author);
        }

        var ticket = await query.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Ticket", id);

        // Return 404 rather than 403 so customers cannot probe other people's ticket ids.
        if (!currentUser.IsStaff && ticket.CreatedById != currentUser.Id)
        {
            throw new NotFoundException("Ticket", id);
        }

        return ticket;
    }

    private void EnsureStaff()
    {
        if (!currentUser.IsStaff)
        {
            throw new ForbiddenException("Only agents and admins can do this.");
        }
    }

    private TicketDetailDto ToDetail(Ticket t) => new(
        t.Id,
        t.Title,
        t.Description,
        t.Status,
        t.Priority,
        t.Category,
        new PersonDto(t.CreatedById, t.CreatedBy?.DisplayName ?? string.Empty),
        t.AssignedTo is null ? null : new PersonDto(t.AssignedTo.Id, t.AssignedTo.DisplayName),
        t.AiSummary,
        t.AiTriaged,
        t.CreatedAt,
        t.UpdatedAt,
        t.ResolvedAt,
        [.. t.Comments
            .Where(c => currentUser.IsStaff || !c.IsInternal)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id, new PersonDto(c.AuthorId, c.Author?.DisplayName ?? string.Empty), c.Body, c.IsInternal, c.CreatedAt))],
        [.. Enum.GetValues<TicketStatus>().Where(s => s != t.Status && t.CanMoveTo(s) && (currentUser.IsStaff || s == TicketStatus.Closed))]);
}
