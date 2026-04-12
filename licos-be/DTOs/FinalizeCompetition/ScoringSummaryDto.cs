namespace licos_be.DTOs.FinalizeCompetition
{
    public class ScoringSummaryDto
    {
        public int GradedSubmissions { get; set; }
        public int UngradedSubmissions { get; set; }
        public double CompletionRate { get; set; }
    }
}
