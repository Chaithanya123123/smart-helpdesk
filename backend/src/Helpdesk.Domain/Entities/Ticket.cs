using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;

namespace Helpdesk.Domain.Entities;

/// <summary>
/// Aggregate root. All state changes go through methods so the business rules
/// (allowed status transitions, who may comment) live in one place.
/// </summary>
public class Ticket
{
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed],
        [TicketStatus.InProgress] = [TicketStatus.Open, TicketStatus.Resolved, TicketStatus.Closed],
        [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.InProgress],
        [TicketStatus.Closed] = [TicketStatus.InProgress],
    };

    private readonly List<Comment> _comments = [];

    private Ticket() { } // EF Core

    public Ticket(string title, string description, TicketCategory category, TicketPriority priority, int createdById)
    {
        Title = title.Trim();
        Description = description.Trim();
        Category = category;
        Priority = priority;
        CreatedById = createdById;
        Status = TicketStatus.Open;
        CreatedAt = UpdatedAt = DateTimeOffset.UtcNow;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TicketStatus Status { get; private set; }
    public TicketPriority Priority { get; private set; }
    public TicketCategory Category { get; private set; }

    public int CreatedById { get; private set; }
    public User? CreatedBy { get; private set; }
    public int? AssignedToId { get; private set; }
    public User? AssignedTo { get; private set; }

    /// <summary>Short summary written by the AI assistant when the ticket was created.</summary>
    public string? AiSummary { get; private set; }

    /// <summary>True when category/priority came from the AI suggestion rather than the user.</summary>
    public bool AiTriaged { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    public IReadOnlyCollection<Comment> Comments => _comments.AsReadOnly();

    public void UpdateDetails(string title, string description, TicketCategory category, TicketPriority priority)
    {
        if (Status == TicketStatus.Closed)
        {
            throw new DomainException("A closed ticket cannot be edited. Reopen it first.");
        }

        Title = title.Trim();
        Description = description.Trim();
        Category = category;
        Priority = priority;
        Touch();
    }

    public void ApplyAiTriage(TicketCategory category, TicketPriority priority, string? summary)
    {
        Category = category;
        Priority = priority;
        AiSummary = summary;
        AiTriaged = true;
    }

    public void AssignTo(User agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        if (!agent.IsStaff)
        {
            throw new DomainException("Tickets can only be assigned to agents or admins.");
        }

        AssignedToId = agent.Id;
        AssignedTo = agent;
        if (Status == TicketStatus.Open)
        {
            Status = TicketStatus.InProgress;
        }

        Touch();
    }

    public void Unassign()
    {
        AssignedToId = null;
        AssignedTo = null;
        Touch();
    }

    public bool CanMoveTo(TicketStatus next) => AllowedTransitions[Status].Contains(next);

    public void ChangeStatus(TicketStatus next)
    {
        if (next == Status)
        {
            return;
        }

        if (!CanMoveTo(next))
        {
            throw new DomainException($"Cannot move a ticket from {Status} to {next}.");
        }

        Status = next;
        ResolvedAt = next is TicketStatus.Resolved or TicketStatus.Closed ? ResolvedAt ?? DateTimeOffset.UtcNow : null;
        Touch();
    }

    public Comment AddComment(User author, string body, bool isInternal)
    {
        ArgumentNullException.ThrowIfNull(author);
        if (isInternal && !author.IsStaff)
        {
            throw new DomainException("Only agents can add internal notes.");
        }

        if (Status == TicketStatus.Closed)
        {
            throw new DomainException("A closed ticket cannot receive comments.");
        }

        var comment = new Comment(author.Id, body, isInternal);
        _comments.Add(comment);

        // A customer replying to a resolved ticket reopens it.
        if (!author.IsStaff && Status == TicketStatus.Resolved)
        {
            Status = TicketStatus.Open;
            ResolvedAt = null;
        }

        Touch();
        return comment;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
