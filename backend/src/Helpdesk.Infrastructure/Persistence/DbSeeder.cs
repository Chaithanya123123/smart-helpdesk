using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Persistence;

/// <summary>Demo data so the app is usable straight after `docker compose up`.</summary>
public static class DbSeeder
{
    public const string DemoPassword = "Passw0rd!";

    public static async Task SeedAsync(AppDbContext db, IPasswordService passwords, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(passwords);

        if (await db.Users.AnyAsync(ct))
        {
            return;
        }

        User Make(string email, string name, UserRole role)
        {
            var user = new User(email, name, role);
            user.SetPasswordHash(passwords.Hash(user, DemoPassword));
            return user;
        }

        var admin = Make("admin@helpdesk.local", "Asha Admin", UserRole.Admin);
        var agent = Make("agent@helpdesk.local", "Ravi Agent", UserRole.Agent);
        var agent2 = Make("agent2@helpdesk.local", "Meera Agent", UserRole.Agent);
        var customer = Make("customer@helpdesk.local", "Kiran Customer", UserRole.Customer);
        var customer2 = Make("priya@helpdesk.local", "Priya Customer", UserRole.Customer);
        db.Users.AddRange(admin, agent, agent2, customer, customer2);
        await db.SaveChangesAsync(ct);

        var samples = new (string Title, string Desc, TicketCategory Cat, TicketPriority Pri, User By, User? To, TicketStatus Status)[]
        {
            ("VPN disconnects every 10 minutes", "Since yesterday the VPN client drops the connection every 10 minutes when working from home. Wi-Fi is stable.", TicketCategory.Network, TicketPriority.High, customer, agent, TicketStatus.InProgress),
            ("Cannot log in to payroll portal", "I get 'account locked' when I try to log in to the payroll portal. I need to submit my timesheet today.", TicketCategory.Access, TicketPriority.High, customer2, null, TicketStatus.Open),
            ("Laptop battery drains very fast", "My laptop battery goes from 100% to 20% in about an hour, even with only email open.", TicketCategory.Hardware, TicketPriority.Medium, customer, agent2, TicketStatus.InProgress),
            ("Excel crashes when opening large files", "Excel closes without an error when I open the monthly sales workbook (about 40 MB).", TicketCategory.Software, TicketPriority.Medium, customer2, agent, TicketStatus.Resolved),
            ("Charged twice for the annual subscription", "My card was charged twice for the annual plan on 1 December. Please refund one of the charges.", TicketCategory.Billing, TicketPriority.High, customer, null, TicketStatus.Open),
            ("Production database server is down", "The main production database is not responding and all customers see errors on checkout. Outage started at 09:05.", TicketCategory.Network, TicketPriority.Critical, customer2, agent, TicketStatus.Open),
            ("VPN connection drops on home Wi-Fi", "VPN keeps disconnecting on my home Wi-Fi. Reinstalling the client did not help.", TicketCategory.Network, TicketPriority.Medium, customer2, agent2, TicketStatus.Resolved),
            ("Request access to the shared marketing drive", "Please give me read and write access to the shared marketing drive for the new campaign.", TicketCategory.Access, TicketPriority.Low, customer, agent2, TicketStatus.Closed),
            ("Printer on 3rd floor shows paper jam", "The printer near the lift on the 3rd floor shows a paper jam, but there is no paper stuck.", TicketCategory.Hardware, TicketPriority.Low, customer, null, TicketStatus.Open),
            ("Password reset email never arrives", "I clicked 'forgot password' three times but the reset email never arrives, not even in spam.", TicketCategory.Access, TicketPriority.Medium, customer2, agent, TicketStatus.Resolved),
            ("Outlook keeps asking for password", "Outlook asks for my password every few minutes after the latest Windows update.", TicketCategory.Software, TicketPriority.Medium, customer, null, TicketStatus.Open),
            ("Monitor flickers when connected via HDMI", "The external monitor flickers on and off when connected through the docking station HDMI port.", TicketCategory.Hardware, TicketPriority.Low, customer2, agent2, TicketStatus.Closed),
        };

        foreach (var s in samples)
        {
            var ticket = new Ticket(s.Title, s.Desc, s.Cat, s.Pri, s.By.Id);
            if (s.To is not null)
            {
                ticket.AssignTo(s.To);
            }

            if (s.Status is TicketStatus.Resolved or TicketStatus.Closed)
            {
                ticket.AddComment(s.To ?? agent, "We found the cause and applied a fix. Please confirm it works for you.", isInternal: false);
                ticket.ChangeStatus(TicketStatus.Resolved);
                if (s.Status == TicketStatus.Closed)
                {
                    ticket.ChangeStatus(TicketStatus.Closed);
                }
            }

            db.Tickets.Add(ticket);
        }

        await db.SaveChangesAsync(ct);
    }
}
