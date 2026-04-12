namespace licos_fe.DTOs.FinalizeCompetition
{
    public class FinalizeTimelineDto
    {
        public DateTime SubmissionCloseAt { get; set; }
        public DateTime? VotingCloseAt { get; set; }
        public DateTime? ResultsPublishedAt { get; set; }
        public DateTime? AppealCloseAt { get; set; }
        public DateTime? AwardedAt { get; set; }
    }
}
