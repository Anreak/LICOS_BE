namespace licos_be.DTOs.Submission;

public class SubmissionVersionResponseDto
{
    public Guid SubmissionVersionId { get; set; }
    public int VersionNumber { get; set; }
    public string Title { get; set; } = null!;
    public string? Summary { get; set; }
    public string? SourceCodeUrl { get; set; }
    public string? DemoUrl { get; set; }
    public string? ReleaseNotes { get; set; }
    public bool IsValid { get; set; }
    public bool IsLate { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? VersionLabel { get; set; }
}
