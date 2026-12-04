using Anthropic;
using Helpdesk.Application.Ai;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Helpdesk.UnitTests.Ai;

public class ClaudeTicketAssistantTests
{
    /// <summary>Points the SDK at a closed local port, so every call fails fast without a network or a key.</summary>
    private static ClaudeTicketAssistant UnreachableClaude() => new(
        new AnthropicClient { ApiKey = "test-key", BaseUrl = "http://127.0.0.1:9", MaxRetries = 0, Timeout = TimeSpan.FromSeconds(5) },
        Options.Create(new AiOptions { ApiKey = "test-key" }),
        new RuleBasedTicketAssistant(),
        NullLogger<ClaudeTicketAssistant>.Instance);

    [Fact]
    public async Task Triage_falls_back_to_rules_when_the_api_is_unreachable()
    {
        var result = await UnreachableClaude().TriageAsync("VPN down", "VPN outage for all users", CancellationToken.None);

        Assert.Equal(RuleBasedTicketAssistant.SourceName, result.Source);
        Assert.Equal(TicketCategory.Network, result.Category);
    }

    [Fact]
    public async Task Draft_reply_falls_back_to_rules_when_the_api_is_unreachable()
    {
        var context = new ReplyContext("Excel crash", "Excel crashes", TicketCategory.Software, [], []);
        var reply = await UnreachableClaude().DraftReplyAsync(context, CancellationToken.None);

        Assert.Equal(RuleBasedTicketAssistant.SourceName, reply.Source);
    }
}
