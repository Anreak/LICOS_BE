using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs.Submission;

public class CreateSubmissionDto
{
    [Required]
    public Guid CompetitionId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = null!;

    [MaxLength(1000)]
    public string? Summary { get; set; }

    [Url]
    public string? SourceCodeUrl { get; set; }

    [Url]
    public string? DemoUrl { get; set; }
}
