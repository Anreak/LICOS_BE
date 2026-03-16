namespace licos_be.DTOs.Score
{
    public class ScoreRequestDto
    {
        public List<CriterionScoreDto> Scores { get; set; } = new();
    }
}
