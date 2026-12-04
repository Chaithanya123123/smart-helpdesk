namespace Helpdesk.Domain.Enums;

public enum UserRole
{
    Customer = 0,
    Agent = 1,
    Admin = 2,
}

public enum TicketStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Closed = 3,
}

public enum TicketPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3,
}

public enum TicketCategory
{
    Other = 0,
    Hardware = 1,
    Software = 2,
    Network = 3,
    Access = 4,
    Billing = 5,
}
