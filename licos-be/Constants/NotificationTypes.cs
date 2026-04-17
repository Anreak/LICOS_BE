namespace licos_be.Constants
{
    public class NotificationTypes
    {
        public const string CompetitionReminder = "COMPETITION_REMINDER";
        public const string CompetitionResult = "COMPETITION_RESULT";
        public const string CompetitionCancelled = "COMPETITION_CANCELLED";
        public const string TeamInvitation = "TEAM_INVITATION";
        public const string SystemAlert = "SYSTEM_ALERT";        
        // UC-47
        public const string PendingAccessRequest = "PENDING_ACCESS_REQUEST";
        public const string AccessApproved = "ACCESS_APPROVED";

        // UC-48
        public const string SubmissionDeadlineReminder = "SUBMISSION_DEADLINE_REMINDER";

        // UC-49
        public const string ScoreChanged = "SCORE_CHANGED";

        // UC-50
        public const string RestrictChat = "RESTRICT_CHAT";

        // UC-MEN-02
        public const string CompetitionSuspended = "COMPETITION_SUSPENDED";
        public const string CompetitionResumed = "COMPETITION_RESUMED";

        // UC-ORG-04
        // Team Notifications
        public const string TeamInvitationCancelled = "TEAM_INVITATION_CANCELLED";
        public const string TeamDeleted = "TEAM_DELETED";

        // Competition Participant Notifications
        public const string ParticipantRemoved = "PARTICIPANT_REMOVED";

        public const string CompetitionClosed = "COMPETITION_CLOSED";
        public const string JudgeGradingReminder = "JUDGE_GRADING_REMINDER";
        public const string CertificateAwarded = "CERTIFICATE_AWARDED";
    }
}


