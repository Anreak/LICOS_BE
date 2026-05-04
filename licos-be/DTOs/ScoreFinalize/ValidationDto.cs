namespace licos_be.DTOs.ScoreFinalize
{
    public class ValidationDto
    {
        public bool IsVotingClosed { get; set; }
        public bool HasSubmissions { get; set; }
        public bool AllGraded { get; set; }
        public int TotalSubmissions { get; set; }
        public int GradedSubmissions { get; set; }
        public int RequiredJudgeCount { get; set; }
    }
}
