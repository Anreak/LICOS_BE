namespace licos_be.DTOs.Score
{
    public class ScoringCriterionDto
    {
        public Guid CriterionId { get; set; }

        public decimal? RawScore { get; set; }

        public string? Comment { get; set; }
    }
}
