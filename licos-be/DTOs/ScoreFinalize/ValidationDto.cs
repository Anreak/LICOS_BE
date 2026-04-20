namespace licos_be.DTOs.ScoreFinalize
{
    public class ValidationDto
    {
        public bool IsVotingClosed { get; set; }
        public bool HasSubmissions { get; set; }
        public bool AllGraded { get; set; }

    }
}
