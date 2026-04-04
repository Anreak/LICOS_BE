namespace licos_be.DTOs.Score
{
    public class MyCriterionScoreDto
    {
        public Guid CriterionId { get; set; }
        public string CriterionName { get; set; } = null!;
        public decimal RawScore { get; set; }
    }
}
