namespace licos_be.DTOs.Score
{
    public class SubmissionDetailDto
    {
        public Guid SubmissionId { get; set; }

        public string Title { get; set; } = null!;

        public string OwnerName { get; set; } = null!;

        public string OwnerType { get; set; } = null!;

        public List<SubmissionVersionDto> Versions { get; set; } = new();
    }
}
