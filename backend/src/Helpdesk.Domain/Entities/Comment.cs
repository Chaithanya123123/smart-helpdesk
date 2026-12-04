namespace Helpdesk.Domain.Entities;

public class Comment
{
    private Comment() { } // EF Core

    internal Comment(int authorId, string body, bool isInternal)
    {
        AuthorId = authorId;
        Body = body.Trim();
        IsInternal = isInternal;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public int Id { get; private set; }
    public int TicketId { get; private set; }
    public int AuthorId { get; private set; }
    public User? Author { get; private set; }
    public string Body { get; private set; } = string.Empty;

    /// <summary>Internal notes are visible to agents and admins only.</summary>
    public bool IsInternal { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
