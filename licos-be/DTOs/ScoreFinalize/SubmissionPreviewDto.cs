namespace licos_be.DTOs.ScoreFinalize
{
    public class SubmissionPreviewDto
    {
        public Guid SubmissionId { get; set; }
        public string DisplayName { get; set; } = "";
        public decimal JudgeScore { get; set; }
        public int JudgeCount { get; set; }
        public int LikeCount { get; set; }
    }
}
