using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs.Submission;

public sealed class VoteSubmissionRequestDto
{
    // Supported values: TOGGLE, LIKE, UNLIKE.
    [MaxLength(16)]
    public string? Action { get; set; } = "TOGGLE";
}

public sealed class VoteSubmissionResponseDto
{
    public Guid CompetitionId { get; init; }

    public Guid SubmissionId { get; init; }

    public bool IsLiked { get; init; }

    public long LikeCount { get; init; }

    public string ActionResult { get; init; } = string.Empty;

    public DateTime ProcessedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }
}

public sealed class CompetitionVotingSubmissionDto
{
    public Guid SubmissionId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public string? DemoUrl { get; init; }

    public string? DemoThumbnailUrl { get; init; }

    public string OwnerTypeCode { get; init; } = string.Empty;

    public string? OwnerDisplayName { get; init; }

    public string? OwnerAvatarUrl { get; init; }

    public DateTime? LatestSubmittedAt { get; init; }

    public long LikeCount { get; init; }

    public bool IsLikedByCurrentUser { get; init; }
}

public sealed class CompetitionVotingListResponseDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string CompetitionTitle { get; init; } = string.Empty;

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public bool IsVotingOpenNow { get; init; }

    public IReadOnlyCollection<CompetitionVotingSubmissionDto> Submissions { get; init; } = [];
}
