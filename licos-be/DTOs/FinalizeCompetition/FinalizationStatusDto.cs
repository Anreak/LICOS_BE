namespace licos_be.DTOs.FinalizeCompetition
{
    public class FinalizationStatusDto
    {
        public bool CanFinalize { get; set; }
        public List<string> BlockingReasons { get; set; }
    }
}
