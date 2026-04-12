using licos_fe.DTOs.FinalizeCompetition;

namespace licos_be.DTOs.FinalizeCompetition
{
    public class FinalizeReportDto
    {
        public CompetitionSummaryDto Competition { get; set; }
        public ParticipationSummaryDto Participation { get; set; }
        public SubmissionSummaryDto Submission { get; set; }
        public ScoringSummaryDto Scoring { get; set; }
        public VotingSummaryDto Voting { get; set; }
        public ResultSummaryDto Result { get; set; }
        public FinalizationStatusDto Finalization { get; set; }
        public FinalizeTimelineDto Timeline { get; set; }
        public TimelineStatusDto TimelineStatus { get; set; }
    }
}
