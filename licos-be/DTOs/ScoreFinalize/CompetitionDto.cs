namespace licos_be.DTOs.ScoreFinalize
{
    public class CompetitionDto
    {
        public string Title { get; set; } = "";
        public string StatusCode { get; set; } = "";
        public string EvaluationModeCode { get; set; } = "";
        public DateTime? VotingCloseAt { get; set; }
        public decimal OrganizerWeightPct { get; set; }
        public decimal LikeWeightPct { get; set; }

        public string ParticipationModeCode { get; set; } = "";
        public bool IsPublished { get; set; }
    }
}
