using Helpdesk.Application.Ai;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Ai;

namespace Helpdesk.UnitTests.Application;

public sealed class TicketServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly User _customer;
    private readonly User _otherCustomer;
    private readonly User _agent;

    public TicketServiceTests()
    {
        _customer = _db.AddUser("kiran@test.local", UserRole.Customer);
        _otherCustomer = _db.AddUser("priya@test.local", UserRole.Customer);
        _agent = _db.AddUser("ravi@test.local", UserRole.Agent);
    }

    private TicketService ServiceFor(User user, ITicketAssistant? assistant = null) => new(
        _db.Context,
        new FakeCurrentUser(user),
        assistant ?? new RuleBasedTicketAssistant(),
        new CreateTicketRequestValidator(),
        new UpdateTicketRequestValidator(),
        new AddCommentRequestValidator(),
        new TicketQueryValidator());

    [Fact]
    public async Task Create_uses_ai_triage_when_category_and_priority_are_missing()
    {
        var service = ServiceFor(_customer);

        var ticket = await service.CreateAsync(
            new CreateTicketRequest("VPN outage", "The VPN is down for all users in the office.", null, null),
            CancellationToken.None);

        Assert.Equal(TicketCategory.Network, ticket.Category);
        Assert.Equal(TicketPriority.Critical, ticket.Priority);
        Assert.True(ticket.AiTriaged);
        Assert.False(string.IsNullOrEmpty(ticket.AiSummary));
    }

    [Fact]
    public async Task Create_keeps_values_the_user_chose()
    {
        var service = ServiceFor(_customer);

        var ticket = await service.CreateAsync(
            new CreateTicketRequest("VPN outage", "The VPN is down for all users.", TicketCategory.Other, TicketPriority.Low),
            CancellationToken.None);

        Assert.Equal(TicketCategory.Other, ticket.Category);
        Assert.Equal(TicketPriority.Low, ticket.Priority);
    }

    [Fact]
    public async Task Create_rejects_invalid_input()
    {
        var service = ServiceFor(_customer);
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() =>
            service.CreateAsync(new CreateTicketRequest("x", "short", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task Customers_only_see_their_own_tickets()
    {
        await ServiceFor(_customer).CreateAsync(new CreateTicketRequest("Mine ticket", "Customer one's problem.", null, null), CancellationToken.None);
        var other = await ServiceFor(_otherCustomer).CreateAsync(new CreateTicketRequest("Other ticket", "Customer two's problem.", null, null), CancellationToken.None);

        var page = await ServiceFor(_customer).SearchAsync(new TicketQuery(), CancellationToken.None);
        Assert.Single(page.Items);
        Assert.Equal("Mine ticket", page.Items[0].Title);

        // Someone else's ticket looks like it does not exist.
        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(_customer).GetAsync(other.Id, CancellationToken.None));

        var agentView = await ServiceFor(_agent).SearchAsync(new TicketQuery(), CancellationToken.None);
        Assert.Equal(2, agentView.TotalCount);
    }

    [Fact]
    public async Task Search_filters_and_pages()
    {
        var service = ServiceFor(_customer);
        for (var i = 1; i <= 12; i++)
        {
            await service.CreateAsync(new CreateTicketRequest($"Printer issue {i}", "The printer does not print.", TicketCategory.Hardware, TicketPriority.Low), CancellationToken.None);
        }

        await service.CreateAsync(new CreateTicketRequest("VPN problem", "VPN drops all the time.", TicketCategory.Network, TicketPriority.High), CancellationToken.None);

        var page2 = await service.SearchAsync(new TicketQuery { Search = "PRINTER", Page = 2, PageSize = 5 }, CancellationToken.None);
        Assert.Equal(12, page2.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal(5, page2.Items.Count);

        var high = await service.SearchAsync(new TicketQuery { Priority = TicketPriority.High }, CancellationToken.None);
        Assert.Equal("VPN problem", Assert.Single(high.Items).Title);
    }

    [Fact]
    public async Task Customers_cannot_assign_or_resolve()
    {
        var ticket = await ServiceFor(_customer).CreateAsync(new CreateTicketRequest("Broken mouse", "My mouse stopped working.", null, null), CancellationToken.None);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ServiceFor(_customer).AssignAsync(ticket.Id, new AssignTicketRequest(_agent.Id), CancellationToken.None));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ServiceFor(_customer).ChangeStatusAsync(ticket.Id, new ChangeStatusRequest(TicketStatus.Resolved), CancellationToken.None));

        // ...but they may close their own ticket.
        var closed = await ServiceFor(_customer).ChangeStatusAsync(ticket.Id, new ChangeStatusRequest(TicketStatus.Closed), CancellationToken.None);
        Assert.Equal(TicketStatus.Closed, closed.Status);
    }

    [Fact]
    public async Task Internal_notes_are_hidden_from_customers()
    {
        var ticket = await ServiceFor(_customer).CreateAsync(new CreateTicketRequest("Broken mouse", "My mouse stopped working.", null, null), CancellationToken.None);
        await ServiceFor(_agent).AddCommentAsync(ticket.Id, new AddCommentRequest("Check warranty first", IsInternal: true), CancellationToken.None);
        await ServiceFor(_agent).AddCommentAsync(ticket.Id, new AddCommentRequest("We are on it", IsInternal: false), CancellationToken.None);

        var customerView = await ServiceFor(_customer).GetAsync(ticket.Id, CancellationToken.None);
        var agentView = await ServiceFor(_agent).GetAsync(ticket.Id, CancellationToken.None);

        Assert.Equal("We are on it", Assert.Single(customerView.Comments).Body);
        Assert.Equal(2, agentView.Comments.Count);
    }

    [Fact]
    public async Task Similar_finds_resolved_tickets_with_overlapping_words()
    {
        var agentService = ServiceFor(_agent);
        var old = await agentService.CreateAsync(new CreateTicketRequest("VPN disconnects on home wifi", "VPN client disconnects every few minutes at home.", null, null), CancellationToken.None);
        await agentService.ChangeStatusAsync(old.Id, new ChangeStatusRequest(TicketStatus.Resolved), CancellationToken.None);
        await agentService.CreateAsync(new CreateTicketRequest("Printer jam", "Printer shows paper jam on floor 3.", null, null), CancellationToken.None);

        var current = await agentService.CreateAsync(new CreateTicketRequest("VPN keeps disconnecting", "My VPN disconnects at home every hour.", null, null), CancellationToken.None);
        var similar = await agentService.FindSimilarAsync(current.Id, 5, CancellationToken.None);

        Assert.Equal(old.Id, Assert.Single(similar).Id);
    }

    [Fact]
    public async Task Suggest_reply_returns_the_assistant_draft()
    {
        var ticket = await ServiceFor(_customer).CreateAsync(new CreateTicketRequest("Excel crash", "Excel crashes when I open a big file.", null, null), CancellationToken.None);
        var draft = await ServiceFor(_agent).SuggestReplyAsync(ticket.Id, CancellationToken.None);

        Assert.Contains("Excel crash", draft.Text, StringComparison.Ordinal);
        Assert.Equal(RuleBasedTicketAssistant.SourceName, draft.Source);
    }

    public void Dispose() => _db.Dispose();
}
