namespace licos_be.DTOs.Score
{
    public class MyCompetitionScoreDto
    {
        public Guid SubmissionId { get; set; }
        public string? Title { get; set; }
        public DateTime? AppealCloseAt { get; set; }

        public decimal OrganizerRawScore { get; set; }
        public decimal OrganizerNormalizedScore { get; set; }

        public int LikeCount { get; set; }
        public decimal LikeNormalizedScore { get; set; }

        public decimal FinalScore { get; set; }
        public int? RankNumber { get; set; }

        public List<MyCriterionScoreDto> CriteriaScores { get; set; } = new();
    }
}
