namespace licos_be.DTOs.Score
{
    public class ScoreSubmissionDetailDto
    {
        public Guid SubmissionId { get; set; }
        public string Title { get; set; } = null!;
        public DateTime? SubmittedAt { get; set; }
        public int AttachmentCount { get; set; }
        public string? Summary { get; set; }
        public string? SourceCodeUrl { get; set; }
        public string? DemoUrl { get; set; }
        public string? ArtifactPath { get; set; }

    }
}
