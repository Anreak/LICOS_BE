namespace licos_be.DTOs.Score
{
    public class MyCompetitionDto
    {
        public Guid CompetitionId { get; set; }
        public string CompetitionCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string StatusCode { get; set; } = null!;
        public string ParticipationModeCode { get; set; } = null!;
        public DateTime OpenAt { get; set; }
        public DateTime? CloseAt { get; set; }

        public decimal? FinalScore { get; set; }
        public int? RankNumber { get; set; }

    }
}
