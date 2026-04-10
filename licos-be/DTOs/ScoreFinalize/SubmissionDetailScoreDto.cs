using licos_be.DTOs.Score;

namespace licos_be.DTOs.ScoreFinalize
{
    public class SubmissionDetailScoreDto
    {
        public Guid SubmissionId { get; set; }
        public string Title { get; set; } = null!;
        public string Name { get; set; } = null!;

        public decimal OrganizerRawScore { get; set; }
        public decimal OrganizerNormalizedScore { get; set; }

        public int LikeCount { get; set; }
        public decimal LikeNormalizedScore { get; set; }

        public decimal FinalScore { get; set; }
        public int? RankNumber { get; set; }

        public List<MyCriterionScoreDto> CriteriaScores { get; set; } = new();
    }
}
