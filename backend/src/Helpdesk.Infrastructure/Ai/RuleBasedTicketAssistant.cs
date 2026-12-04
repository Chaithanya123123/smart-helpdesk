using Helpdesk.Application.Ai;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Infrastructure.Ai;

/// <summary>
/// Keyword-based fallback. Used when no Claude API key is configured, in tests and CI,
/// and whenever the Claude call fails, so ticket creation never depends on an external service.
/// </summary>
public sealed class RuleBasedTicketAssistant : ITicketAssistant
{
    public const string SourceName = "rules";

    private static readonly (TicketCategory Category, string[] Words)[] CategoryWords =
    [
        (TicketCategory.Network, ["vpn", "wifi", "wi-fi", "network", "internet", "dns", "firewall", "latency", "ethernet", "server", "outage"]),
        (TicketCategory.Access, ["password", "login", "log in", "locked", "access", "permission", "account", "mfa", "2fa", "sso", "reset"]),
        (TicketCategory.Hardware, ["laptop", "printer", "monitor", "keyboard", "mouse", "battery", "screen", "docking", "hdmi", "headset"]),
        (TicketCategory.Billing, ["invoice", "charged", "charge", "refund", "billing", "payment", "subscription", "card"]),
        (TicketCategory.Software, ["excel", "outlook", "word", "crash", "install", "update", "app", "software", "error", "bug", "teams"]),
    ];

    private static readonly string[] CriticalWords = ["outage", "down", "all users", "all customers", "production", "data loss", "security breach", "ransomware"];
    private static readonly string[] HighWords = ["urgent", "asap", "cannot work", "can't work", "blocked", "today", "deadline", "locked", "charged twice"];
    private static readonly string[] LowWords = ["when you have time", "minor", "cosmetic", "request", "nice to have", "question"];

    public Task<TriageSuggestion> TriageAsync(string title, string description, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(description);
        var text = $"{title} {description}".ToLowerInvariant();

        var category = CategoryWords
            .Select(c => (c.Category, Hits: c.Words.Count(w => text.Contains(w, StringComparison.Ordinal))))
            .Where(c => c.Hits > 0)
            .OrderByDescending(c => c.Hits)
            .Select(c => c.Category)
            .FirstOrDefault(TicketCategory.Other);

        var priority =
            CriticalWords.Any(w => text.Contains(w, StringComparison.Ordinal)) ? TicketPriority.Critical :
            HighWords.Any(w => text.Contains(w, StringComparison.Ordinal)) ? TicketPriority.High :
            LowWords.Any(w => text.Contains(w, StringComparison.Ordinal)) ? TicketPriority.Low :
            TicketPriority.Medium;

        var summary = FirstSentence(description);
        return Task.FromResult(new TriageSuggestion(category, priority, summary, SourceName));
    }

    public Task<DraftReply> DraftReplyAsync(ReplyContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var nextStep = context.Category switch
        {
            TicketCategory.Network => "Could you restart your router and the VPN client, then tell us whether the problem continues?",
            TicketCategory.Access => "We have started an account check. Please try signing in again in 15 minutes and let us know the exact error if it still fails.",
            TicketCategory.Hardware => "Could you send the device's asset tag and a photo of any error on screen?",
            TicketCategory.Billing => "We are checking the transaction with our billing team and will confirm the refund status within one business day.",
            TicketCategory.Software => "Could you tell us the app version and whether the problem also happens after a restart?",
            _ => "Could you share any extra details, such as when it started and any error messages?",
        };

        var similarHint = context.SimilarResolvedTitles.Count > 0
            ? $" A similar issue (\"{context.SimilarResolvedTitles[0]}\") was solved recently, so we expect to fix this quickly."
            : string.Empty;

        var text = $"Hi, thanks for reporting \"{context.Title}\". {nextStep}{similarHint}\n\nBest regards,\nIT Support";
        return Task.FromResult(new DraftReply(text, SourceName));
    }

    private static string FirstSentence(string text)
    {
        var trimmed = text.Trim();
        var end = trimmed.IndexOfAny(['.', '!', '?', '\n']);
        var sentence = end > 0 ? trimmed[..(end + 1)] : trimmed;
        return sentence.Length > 200 ? sentence[..197] + "..." : sentence;
    }
}
