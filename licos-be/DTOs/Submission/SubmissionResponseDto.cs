namespace licos_be.DTOs.Submission;

public class SubmissionResponseDto
{
    public Guid SubmissionId { get; set; }
    public Guid CompetitionId { get; set; }
    public string CompetitionTitle { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string StatusCode { get; set; } = null!;
    public int LastVersionNumber { get; set; }
    public DateTime? LatestSubmittedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Latest version details
    public SubmissionVersionResponseDto? LatestVersion { get; set; }
}
