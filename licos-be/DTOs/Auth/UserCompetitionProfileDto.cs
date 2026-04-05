namespace licos_be.DTOs.Auth
{
    public class UserCompetitionProfileDto
    {
        public Guid CompetitionId { get; set; }
        public string CompetitionCode { get; set; } = null!;
        public string Title { get; set; } = null!;
        public string ParticipationModeCode { get; set; } = null!;
        public DateTime OpenAt { get; set; }
        public DateTime? CloseAt { get; set; }

        public int? RankNumber { get; set; }
    }
}
