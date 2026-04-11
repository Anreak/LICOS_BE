namespace licos_be.DTOs.FinalizeCompetition
{
    public class FinalizeCompetitionResultDto
    {
        public Guid CompetitionId { get; set; }
        public string StatusCode { get; set; } = "";
        public DateTime ClosedAt { get; set; }
    }
}
