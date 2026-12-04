using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;

namespace Helpdesk.UnitTests.Domain;

public class TicketTests
{
    private static User Agent() => new("agent@test.local", "Agent", UserRole.Agent);
    private static User Customer() => new("cust@test.local", "Customer", UserRole.Customer);
    private static Ticket NewTicket() => new("Printer broken", "The printer shows an error.", TicketCategory.Hardware, TicketPriority.Low, 1);

    [Fact]
    public void New_ticket_starts_open()
    {
        var ticket = NewTicket();
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.AssignedToId);
    }

    [Fact]
    public void Assigning_an_open_ticket_moves_it_to_in_progress()
    {
        var ticket = NewTicket();
        ticket.AssignTo(Agent());
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void Cannot_assign_to_a_customer()
    {
        var ticket = NewTicket();
        Assert.Throws<DomainException>(() => ticket.AssignTo(Customer()));
    }

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.Resolved, true)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed, true)]
    [InlineData(TicketStatus.Closed, TicketStatus.Open, false)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Open, false)]
    public void Status_transitions_follow_the_workflow(TicketStatus from, TicketStatus to, bool allowed)
    {
        var ticket = NewTicket();
        if (from == TicketStatus.Resolved)
        {
            ticket.ChangeStatus(TicketStatus.Resolved);
        }
        else if (from == TicketStatus.Closed)
        {
            ticket.ChangeStatus(TicketStatus.Closed);
        }

        if (allowed)
        {
            ticket.ChangeStatus(to);
            Assert.Equal(to, ticket.Status);
        }
        else
        {
            Assert.Throws<DomainException>(() => ticket.ChangeStatus(to));
        }
    }

    [Fact]
    public void Resolving_sets_resolved_at_and_reopening_clears_it()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Resolved);
        Assert.NotNull(ticket.ResolvedAt);

        ticket.ChangeStatus(TicketStatus.InProgress);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Customer_reply_reopens_a_resolved_ticket()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Resolved);

        ticket.AddComment(Customer(), "Still broken", isInternal: false);

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Single(ticket.Comments);
    }

    [Fact]
    public void Customers_cannot_add_internal_notes()
    {
        var ticket = NewTicket();
        Assert.Throws<DomainException>(() => ticket.AddComment(Customer(), "secret", isInternal: true));
    }

    [Fact]
    public void Closed_tickets_cannot_be_edited_or_commented()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.Closed);

        Assert.Throws<DomainException>(() => ticket.UpdateDetails("New title", "New description", TicketCategory.Other, TicketPriority.Low));
        Assert.Throws<DomainException>(() => ticket.AddComment(Agent(), "hello", isInternal: false));
    }
}
