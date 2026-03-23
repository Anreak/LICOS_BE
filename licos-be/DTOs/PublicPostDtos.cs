using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs;

// ───────── Request DTOs ─────────

public class CreatePublicPostDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = null!;

    [MaxLength(1000)]
    public string? Excerpt { get; set; }

    [Required]
    public string ContentHtml { get; set; } = null!;

    /// <summary>
    /// "DRAFT" or "PUBLISHED"
    /// </summary>
    [Required]
    [MaxLength(16)]
    public string StatusCode { get; set; } = "DRAFT";

    /// <summary>
    /// Optional cover image uploaded to Cloudinary
    /// </summary>
    public IFormFile? CoverImage { get; set; }
}

public class UpdatePublicPostDto
{
    [Required]
    public Guid PublicPostId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = null!;

    [MaxLength(1000)]
    public string? Excerpt { get; set; }

    [Required]
    public string ContentHtml { get; set; } = null!;

    [Required]
    [MaxLength(16)]
    public string StatusCode { get; set; } = "DRAFT";

    /// <summary>
    /// Optional: new cover image to replace existing one
    /// </summary>
    public IFormFile? CoverImage { get; set; }
}

// ───────── Response DTO ─────────

public class PublicPostResponseDto
{
    public Guid PublicPostId { get; set; }
    public string PostCode { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Excerpt { get; set; }
    public string ContentHtml { get; set; } = null!;
    public string StatusCode { get; set; } = null!;
    public string? CoverMediaUrl { get; set; }
    public Guid? CoverMediaId { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? CreatedByUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class AuthorCompetitionDto
{
    public string CompetitionCode { get; set; } = null!;
    public string Title { get; set; } = null!;
}

public class AuthorProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string? Role { get; set; }
    public List<AuthorCompetitionDto> OrganizedCompetitions { get; set; } = new();
}

public class PublicPostDetailResponseDto : PublicPostResponseDto
{
    public AuthorProfileDto? Author { get; set; }
}
