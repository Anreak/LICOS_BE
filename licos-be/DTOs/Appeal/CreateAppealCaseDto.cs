using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs.Appeal;

public class CreateAppealCaseDto
{
    [Required]
    public Guid CompetitionId { get; set; }

    [Required]
    [MaxLength(2000)]
    public string AppealReason { get; set; } = null!;

    [MaxLength(200)]
    public string? TargetScoreComponent { get; set; }
}
