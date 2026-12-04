using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Dashboard;

public sealed record CountItem(string Key, int Count);

public sealed record DashboardStats(
    int Total,
    int OpenCount,
    int UnassignedCount,
    int CriticalOpenCount,
    int AssignedToMe,
    IReadOnlyList<CountItem> ByStatus,
    IReadOnlyList<CountItem> ByPriority,
    IReadOnlyList<CountItem> ByCategory);

public sealed class DashboardService(IApplicationDbContext db, ICurrentUser currentUser)
{
    public async Task<DashboardStats> GetStatsAsync(CancellationToken ct)
    {
        // Small projection, grouped in memory: simple and provider-agnostic.
        var rows = await db.Tickets.AsNoTracking()
            .Select(t => new { t.Status, t.Priority, t.Category, t.AssignedToId })
            .ToListAsync(ct);

        static IReadOnlyList<CountItem> Count<T>(IEnumerable<T> values) where T : struct, Enum =>
            [.. Enum.GetValues<T>().Select(v => new CountItem(v.ToString(), values.Count(x => x.Equals(v))))];

        var active = rows.Where(r => r.Status is TicketStatus.Open or TicketStatus.InProgress).ToList();

        return new DashboardStats(
            rows.Count,
            active.Count,
            active.Count(r => r.AssignedToId is null),
            active.Count(r => r.Priority == TicketPriority.Critical),
            active.Count(r => r.AssignedToId == currentUser.Id),
            Count(rows.Select(r => r.Status)),
            Count(active.Select(r => r.Priority)),
            Count(active.Select(r => r.Category)));
    }
}
