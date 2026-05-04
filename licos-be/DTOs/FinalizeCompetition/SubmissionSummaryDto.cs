namespace licos_be.DTOs.FinalizeCompetition
{
    public class SubmissionSummaryDto
    {
        public int TotalSubmissions { get; set; }
        public int ValidSubmissions { get; set; }
        public int WithdrawnSubmissions { get; set; }
        public int DisqualifiedSubmissions { get; set; }
    }
}
