namespace licos_be.DTOs.Score
{
    public class ScoreRequestDto
    {
        public Guid CompetitionId { get; set; }

        public Guid ScoredVersionId { get; set; }
        public List<ScoringCriterionDto> Scores { get; set; } = new();
    }
}
