namespace licos_be.DTOs.Leaderboard
{
    public class OfficialLeaderboardDto
    {
        public int? RankNumber { get; set; }
        public Guid SubmissionId { get; set; }
        public string EvaluationModeCode { get; set; } = "";
        public string Name { get; set; }
        public decimal FinalScore { get; set; }
        public decimal OrganizerNormalizedScore { get; set; }
        public decimal LikeNormalizedScore { get; set; }
        public int LikeCount { get; set; }
    }
}
