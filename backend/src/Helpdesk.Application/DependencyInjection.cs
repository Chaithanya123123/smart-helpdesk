using FluentValidation;
using Helpdesk.Application.Auth;
using Helpdesk.Application.Dashboard;
using Helpdesk.Application.Tickets;
using Helpdesk.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<AuthService>();
        services.AddScoped<TicketService>();
        services.AddScoped<UserService>();
        services.AddScoped<DashboardService>();
        return services;
    }
}
