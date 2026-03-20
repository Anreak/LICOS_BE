namespace licos_be.DTOs.Score
{
    public class ScoreSheetDto
    {

        public Guid SubmissionId { get; set; }

        public List<CriterionScoreDto> Criteria { get; set; } = new();

        public decimal TotalScore { get; set; }

    }
}
