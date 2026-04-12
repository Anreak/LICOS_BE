namespace licos_be.DTOs.FinalizeCompetition
{
    public class TimelineStatusDto
    {
        public bool IsSubmissionClosed { get; set; }
        public bool IsVotingClosed { get; set; }
        public bool IsResultPublished { get; set; }
        public bool IsAppealClosed { get; set; }
        public bool IsAwarded { get; set; }
        public bool IsFinalized { get; set; }
    }
}
