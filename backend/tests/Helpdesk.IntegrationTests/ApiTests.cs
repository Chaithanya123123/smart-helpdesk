using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Helpdesk.Application.Auth;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;

namespace Helpdesk.IntegrationTests;

public sealed class ApiTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DbSeeder.DemoPassword));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    [Fact]
    public async Task Health_endpoints_report_healthy()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal("Healthy", await client.GetStringAsync("/health/ready"));
    }

    [Fact]
    public async Task Tickets_require_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_returns_401_problem_details()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("agent@helpdesk.local", "nope"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_then_create_and_read_own_ticket()
    {
        var client = factory.CreateClient();
        var email = $"new{Guid.NewGuid():N}@test.local";
        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "New User", "Str0ngPass"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>(Json);
        Assert.Equal(UserRole.Customer, auth!.User.Role);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var create = await client.PostAsJsonAsync("/api/tickets", new CreateTicketRequest("Wifi is very slow", "The office wifi is slow since this morning.", null, null), Json);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var ticket = await create.Content.ReadFromJsonAsync<TicketDetailDto>(Json);
        Assert.Equal(TicketCategory.Network, ticket!.Category);
        Assert.NotNull(create.Headers.Location);

        var mine = await client.GetFromJsonAsync<PagedResult<TicketSummaryDto>>("/api/tickets", Json);
        Assert.Equal(ticket.Id, Assert.Single(mine!.Items).Id);
    }

    [Fact]
    public async Task Validation_errors_return_400_with_field_errors()
    {
        var client = await LoginAsync("customer@helpdesk.local");
        var response = await client.PostAsJsonAsync("/api/tickets", new { title = "x", description = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("title", out _));
    }

    [Fact]
    public async Task Customer_cannot_use_staff_endpoints()
    {
        var client = await LoginAsync("customer@helpdesk.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Agent_can_assign_resolve_and_illegal_transition_returns_422()
    {
        var client = await LoginAsync("agent@helpdesk.local");
        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", Json);

        var list = await client.GetFromJsonAsync<PagedResult<TicketSummaryDto>>("/api/tickets?status=Open&pageSize=1", Json);
        var id = list!.Items[0].Id;

        var assign = await client.PatchAsJsonAsync($"/api/tickets/{id}/assign", new AssignTicketRequest(me!.Id), Json);
        assign.EnsureSuccessStatusCode();
        var assigned = await assign.Content.ReadFromJsonAsync<TicketDetailDto>(Json);
        Assert.Equal(TicketStatus.InProgress, assigned!.Status);

        (await client.PatchAsJsonAsync($"/api/tickets/{id}/status", new ChangeStatusRequest(TicketStatus.Closed), Json)).EnsureSuccessStatusCode();
        var reopen = await client.PatchAsJsonAsync($"/api/tickets/{id}/status", new ChangeStatusRequest(TicketStatus.Open), Json);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reopen.StatusCode);
    }

    [Fact]
    public async Task Agent_gets_ai_triage_preview_and_reply_draft()
    {
        var client = await LoginAsync("agent@helpdesk.local");

        var triage = await client.PostAsJsonAsync("/api/ai/triage", new { title = "Printer jam", description = "Printer on floor 2 is jammed" });
        triage.EnsureSuccessStatusCode();
        using var triageJson = JsonDocument.Parse(await triage.Content.ReadAsStringAsync());
        Assert.Equal("Hardware", triageJson.RootElement.GetProperty("category").GetString());

        var draft = await client.PostAsync("/api/tickets/1/suggest-reply", null);
        draft.EnsureSuccessStatusCode();
        using var draftJson = JsonDocument.Parse(await draft.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(draftJson.RootElement.GetProperty("text").GetString()));
    }

    [Fact]
    public async Task Only_admin_can_delete()
    {
        var agent = await LoginAsync("agent@helpdesk.local");
        Assert.Equal(HttpStatusCode.Forbidden, (await agent.DeleteAsync("/api/tickets/12")).StatusCode);

        var admin = await LoginAsync("admin@helpdesk.local");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync("/api/tickets/12")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/tickets/12")).StatusCode);
    }
}

public sealed class StaffApiTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DbSeeder.DemoPassword));
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    [Fact]
    public async Task Dashboard_counts_seeded_tickets()
    {
        var client = await LoginAsync("agent@helpdesk.local");
        using var stats = JsonDocument.Parse(await client.GetStringAsync("/api/dashboard"));

        // Other tests in this class may add tickets, so check the seeded minimum.
        Assert.True(stats.RootElement.GetProperty("total").GetInt32() >= 12);
        Assert.Equal(4, stats.RootElement.GetProperty("byStatus").GetArrayLength());
    }

    [Fact]
    public async Task Admin_can_promote_a_customer_to_agent()
    {
        var admin = await LoginAsync("admin@helpdesk.local");
        var customers = await admin.GetFromJsonAsync<List<UserDto>>("/api/users?role=Customer", Json);
        var target = customers!.First(u => u.Email == "priya@helpdesk.local");

        var response = await admin.PatchAsJsonAsync($"/api/users/{target.Id}/role", new { role = "Agent" });
        response.EnsureSuccessStatusCode();

        var staff = await admin.GetFromJsonAsync<List<UserDto>>("/api/users/staff", Json);
        Assert.Contains(staff!, u => u.Id == target.Id);
    }

    [Fact]
    public async Task Admin_cannot_change_own_role()
    {
        var admin = await LoginAsync("admin@helpdesk.local");
        var me = await admin.GetFromJsonAsync<UserDto>("/api/auth/me", Json);
        var response = await admin.PatchAsJsonAsync($"/api/users/{me!.Id}/role", new { role = "Customer" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Customer_can_edit_own_open_ticket_and_comment()
    {
        var client = await LoginAsync("customer@helpdesk.local");
        var created = await (await client.PostAsJsonAsync("/api/tickets", new CreateTicketRequest("Keyboard not working", "Some keys on my keyboard do not respond.", null, null), Json))
            .Content.ReadFromJsonAsync<TicketDetailDto>(Json);

        var update = await client.PutAsJsonAsync($"/api/tickets/{created!.Id}", new UpdateTicketRequest("Keyboard keys not working", "The E and R keys do not respond.", TicketCategory.Hardware, TicketPriority.Low), Json);
        update.EnsureSuccessStatusCode();

        var comment = await client.PostAsJsonAsync($"/api/tickets/{created.Id}/comments", new AddCommentRequest("It is a wireless keyboard.", false), Json);
        Assert.Equal(HttpStatusCode.Created, comment.StatusCode);

        var detail = await client.GetFromJsonAsync<TicketDetailDto>($"/api/tickets/{created.Id}", Json);
        Assert.Equal("Keyboard keys not working", detail!.Title);
        Assert.Single(detail.Comments);
    }

    [Fact]
    public async Task Duplicate_registration_returns_409()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest("agent@helpdesk.local", "Copy", "Str0ngPass"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
