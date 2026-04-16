namespace licos_be.DTOs.Score
{
    public class JudgeGradingStatusDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = "";
        public bool IsGraded { get; set; }
    }
}
