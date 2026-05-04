namespace licos_be.DTOs.Score
{
    public class SubmissionListDto
    {
        public Guid SubmissionId { get; set; }

        public string OwnerName { get; set; } = null!;

        public string ParticipationMode { get; set; } = null!;
        public string EvaluationMode { get; set; } = null!;

        public DateTime? LatestSubmittedAt { get; set; }

        public string StatusCode { get; set; } = null!;
        public string? LatestVersion { get; set; }

        public decimal? CurrentScore { get; set; }

        public int TotalJudgesRequired { get; set; }
        public int TotalJudgesGraded { get; set; }
        public bool IsAssignedToJudge { get; set; }
        public string? ParticipantStatusCode { get; set; }
        public bool IsBlocked { get; set; }
        public bool IsCompetitionOwner { get; set; }

    }
}
