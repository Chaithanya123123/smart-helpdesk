using Anthropic;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Ai;
using Helpdesk.Infrastructure.Ai;
using Helpdesk.Infrastructure.Auth;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Helpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Database: SQLite for zero-setup local dev and tests, PostgreSQL in Docker / production.
        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");

        services.AddDbContext<AppDbContext>(options =>
        {
            if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Auth
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.")
            .ValidateOnStart();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // AI: Claude when a key is configured, otherwise rules only.
        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        services.AddSingleton<RuleBasedTicketAssistant>();
        var apiKey = configuration[$"{AiOptions.SectionName}:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            services.AddSingleton(sp =>
            {
                var ai = sp.GetRequiredService<IOptions<AiOptions>>().Value;
                return new AnthropicClient { ApiKey = ai.ApiKey, Timeout = TimeSpan.FromSeconds(ai.TimeoutSeconds), MaxRetries = 1 };
            });
            services.AddSingleton<ITicketAssistant, ClaudeTicketAssistant>();
        }
        else
        {
            services.AddSingleton<ITicketAssistant>(sp => sp.GetRequiredService<RuleBasedTicketAssistant>());
        }

        return services;
    }

    /// <summary>Creates or migrates the schema and seeds demo data.</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, bool seed)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (db.Database.IsNpgsql())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            // Migrations target PostgreSQL; SQLite (dev/test) builds the schema straight from the model.
            await db.Database.EnsureCreatedAsync();
        }

        if (seed)
        {
            await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordService>());
        }
    }
}
