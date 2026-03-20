namespace licos_be.DTOs.Score
{
    public class CriterionScoreDto
    {
        public Guid CriterionId { get; set; }

        public string CriterionName { get; set; } = null!;

        public string? Description { get; set; }

        public decimal MaxScore { get; set; }

        public decimal? RawScore { get; set; }

        public string? Comment { get; set; }
    }
}
