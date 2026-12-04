using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Ai;

public sealed record TriageSuggestion(
    TicketCategory Category,
    TicketPriority Priority,
    string Summary,
    string Source);

public sealed record ReplyContext(
    string Title,
    string Description,
    TicketCategory Category,
    IReadOnlyList<string> Conversation,
    IReadOnlyList<string> SimilarResolvedTitles);

public sealed record DraftReply(string Text, string Source);

/// <summary>
/// AI features hide behind this port. Infrastructure provides a Claude-backed
/// implementation and a rule-based fallback, so the app (and CI) work without an API key.
/// </summary>
public interface ITicketAssistant
{
    Task<TriageSuggestion> TriageAsync(string title, string description, CancellationToken cancellationToken);
    Task<DraftReply> DraftReplyAsync(ReplyContext context, CancellationToken cancellationToken);
}
