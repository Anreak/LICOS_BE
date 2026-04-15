using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs.Appeal;

public class ResolveAppealCaseDto
{
    [MaxLength(2000)]
    public string? ResolutionSummary { get; set; }

    [Required]
    [MaxLength(50)]
    public string ActionTaken { get; set; } = null!; // APPROVED, REJECTED

    public byte[]? RowVersion { get; set; }

    /// <summary>
    /// The FinalScore captured BEFORE the Grade page updates it.
    /// Used to set OldValue in AppealEvent accurately.
    /// </summary>
    public decimal? OriginalFinalScore { get; set; }
}
