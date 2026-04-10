using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs.Appeal;

public class ResolveAppealCaseDto
{
    [Required]
    [MaxLength(2000)]
    public string ResolutionSummary { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string ActionTaken { get; set; } = null!; // ADJUSTED_SCORE, REJECTED, OTHER

    [Required]
    public byte[] RowVersion { get; set; } = null!;
}
