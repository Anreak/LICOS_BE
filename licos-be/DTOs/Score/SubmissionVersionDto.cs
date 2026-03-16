namespace licos_be.DTOs.Score
{
    public class SubmissionVersionDto
    {
        public Guid VersionId { get; set; }

        public int VersionNumber { get; set; }

        public string FilePath { get; set; } = null!;

        public DateTime SubmittedAt { get; set; }
    }
}
