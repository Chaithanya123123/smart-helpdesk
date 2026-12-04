using Helpdesk.Application.Ai;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Ai;

namespace Helpdesk.UnitTests.Ai;

public class RuleBasedTicketAssistantTests
{
    private readonly RuleBasedTicketAssistant _assistant = new();

    [Theory]
    [InlineData("VPN keeps dropping", "The VPN disconnects on home wifi", TicketCategory.Network)]
    [InlineData("Locked out", "My account is locked after a password reset", TicketCategory.Access)]
    [InlineData("Laptop battery", "Battery drains quickly", TicketCategory.Hardware)]
    [InlineData("Refund please", "I was charged twice on my card", TicketCategory.Billing)]
    [InlineData("Excel crash", "Excel crashes on start", TicketCategory.Software)]
    [InlineData("Hello", "Just saying hi", TicketCategory.Other)]
    public async Task Triage_picks_category_from_keywords(string title, string description, TicketCategory expected)
    {
        var result = await _assistant.TriageAsync(title, description, CancellationToken.None);
        Assert.Equal(expected, result.Category);
        Assert.Equal(RuleBasedTicketAssistant.SourceName, result.Source);
    }

    [Theory]
    [InlineData("Production outage", "Checkout is down for all customers", TicketPriority.Critical)]
    [InlineData("Payroll login", "I am locked out and need it today", TicketPriority.High)]
    [InlineData("Small request", "Minor cosmetic issue in the footer", TicketPriority.Low)]
    [InlineData("Slow laptop", "My laptop is a bit slow in the mornings", TicketPriority.Medium)]
    public async Task Triage_picks_priority_from_urgency_words(string title, string description, TicketPriority expected)
    {
        var result = await _assistant.TriageAsync(title, description, CancellationToken.None);
        Assert.Equal(expected, result.Priority);
    }

    [Fact]
    public async Task Summary_is_the_first_sentence()
    {
        var result = await _assistant.TriageAsync("t", "First sentence here. Second one.", CancellationToken.None);
        Assert.Equal("First sentence here.", result.Summary);
    }

    [Fact]
    public async Task Draft_reply_mentions_the_ticket_and_a_similar_fix()
    {
        var context = new ReplyContext("VPN drops", "desc", TicketCategory.Network, [], ["VPN fixed last week"]);
        var reply = await _assistant.DraftReplyAsync(context, CancellationToken.None);

        Assert.Contains("VPN drops", reply.Text, StringComparison.Ordinal);
        Assert.Contains("VPN fixed last week", reply.Text, StringComparison.Ordinal);
    }
}
