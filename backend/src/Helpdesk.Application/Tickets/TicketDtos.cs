using FluentValidation;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets;

public sealed record PersonDto(int Id, string DisplayName);

public sealed record TicketSummaryDto(
    int Id,
    string Title,
    TicketStatus Status,
    TicketPriority Priority,
    TicketCategory Category,
    PersonDto CreatedBy,
    PersonDto? AssignedTo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int CommentCount);

public sealed record CommentDto(int Id, PersonDto Author, string Body, bool IsInternal, DateTimeOffset CreatedAt);

public sealed record TicketDetailDto(
    int Id,
    string Title,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    TicketCategory Category,
    PersonDto CreatedBy,
    PersonDto? AssignedTo,
    string? AiSummary,
    bool AiTriaged,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolvedAt,
    IReadOnlyList<CommentDto> Comments,
    IReadOnlyList<TicketStatus> AllowedNextStatuses);

public sealed record SimilarTicketDto(int Id, string Title, TicketStatus Status, double Score);

/// <summary>Category and priority are optional: when missing, the AI assistant fills them in.</summary>
public sealed record CreateTicketRequest(
    string Title,
    string Description,
    TicketCategory? Category,
    TicketPriority? Priority);

public sealed record UpdateTicketRequest(
    string Title,
    string Description,
    TicketCategory Category,
    TicketPriority Priority);

public sealed record ChangeStatusRequest(TicketStatus Status);
public sealed record AssignTicketRequest(int? AgentId);
public sealed record AddCommentRequest(string Body, bool IsInternal);

public sealed record TicketQuery
{
    public string? Search { get; init; }
    public TicketStatus? Status { get; init; }
    public TicketPriority? Priority { get; init; }
    public TicketCategory? Category { get; init; }
    public int? AssignedToId { get; init; }
    public bool Mine { get; init; }
    public string SortBy { get; init; } = "updatedAt";
    public bool Descending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(5).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MinimumLength(10).MaximumLength(4000);
        RuleFor(x => x.Category).IsInEnum().When(x => x.Category.HasValue);
        RuleFor(x => x.Priority).IsInEnum().When(x => x.Priority.HasValue);
    }
}

public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(5).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MinimumLength(10).MaximumLength(4000);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class AddCommentRequestValidator : AbstractValidator<AddCommentRequest>
{
    public AddCommentRequestValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
    }
}

public sealed class TicketQueryValidator : AbstractValidator<TicketQuery>
{
    private static readonly string[] SortFields = ["createdAt", "updatedAt", "priority", "status", "title"];

    public TicketQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.SortBy)
            .Must(s => SortFields.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"SortBy must be one of: {string.Join(", ", SortFields)}.");
    }
}
