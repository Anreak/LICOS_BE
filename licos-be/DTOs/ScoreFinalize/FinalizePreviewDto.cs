namespace licos_be.DTOs.ScoreFinalize
{
    public class FinalizePreviewDto
    {
        public CompetitionDto Competition { get; set; } = new();
        public SummaryDto Summary { get; set; } = new();
        public ValidationDto Validation { get; set; } = new();
        public List<SubmissionPreviewDto> Preview { get; set; } = new();
    }
}
