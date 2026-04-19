namespace licos_be.DTOs.Score
{
    public class ScorePageDto
    {
        public ScoreSubmissionDetailDto scoreSubmissionDetail { get; set; } = null!;
        public List<CriterionScoreDto> Scores { get; set; } = new();
        public string EvaluationMode { get; set; } = "";
    }
}
