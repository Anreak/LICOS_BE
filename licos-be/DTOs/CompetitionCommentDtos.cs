namespace licos_be.DTOs;

public sealed class CompetitionCommentCreateRequest
{
    public string? Body { get; init; }
}

public sealed class CompetitionCommentResponse
{
    public Guid CommentId { get; init; }

    public Guid CompetitionId { get; init; }

    public Guid UserId { get; init; }

    public string UserDisplayName { get; init; } = string.Empty;

    public string? UserAvatarUrl { get; init; }

    public string Body { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime? EditedAt { get; init; }

    public bool IsCurrentUserAuthor { get; init; }
}
