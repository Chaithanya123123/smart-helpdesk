using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Helpdesk.Infrastructure.Persistence;

/// <summary>
/// Used only by `dotnet ef migrations add`. Migrations are generated for PostgreSQL,
/// the production database; no server connection is needed to generate them.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=helpdesk;Username=helpdesk;Password=design-time")
            .Options;
        return new AppDbContext(options);
    }
}
