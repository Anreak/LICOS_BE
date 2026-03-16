namespace licos_be.DTOs.Score
{
    public class SubmissionListDto
    {
        public Guid SubmissionId { get; set; }

        public string Title { get; set; } = null!;

        public string OwnerType { get; set; } = null!;

        public string OwnerName { get; set; } = null!;

        public DateTime? LatestSubmittedAt { get; set; }

        public string StatusCode { get; set; } = null!;
    }
}
