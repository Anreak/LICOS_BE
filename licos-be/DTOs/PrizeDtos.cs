using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs;

public class PrizeRewardDto
{
    public Guid PrizeRewardId { get; set; }
    public string RewardName { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Value { get; set; }
    public Guid? ImageId { get; set; }
    public string? ImageUrl { get; set; }
}

public class PrizeDto
{
    public Guid PrizeId { get; set; }
    public Guid CompetitionId { get; set; }
    public string PrizeName { get; set; } = null!;
    public string? PrizeDescription { get; set; }
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }
    public string? CertificateTemplateImageUrl { get; set; }
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<PrizeRewardDto> Rewards { get; set; } = new List<PrizeRewardDto>();
}

public class CreatePrizeRewardDto
{
    [Required]
    [MaxLength(200)]
    public string RewardName { get; set; } = null!;

    [MaxLength(1000)]
    public string? Description { get; set; }
    [Required]
    public decimal Value { get; set; }
    public Guid? ImageId { get; set; }
}

public class CreatePrizeDto
{
    [Required]
    public Guid CompetitionId { get; set; }

    [Required]
    [MaxLength(200)]
    public string PrizeName { get; set; } = null!;

    [MaxLength(1000)]
    public string? PrizeDescription { get; set; } // Acts as/contains Winning Conditions
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }

    [Range(1, 1000)]
    public int? RankFrom { get; set; }

    [Range(1, 1000)]
    public int? RankTo { get; set; }
    public List<CreatePrizeRewardDto> Rewards { get; set; } = new List<CreatePrizeRewardDto>();
}

public class UpdatePrizeDto
{
    [Required]
    [MaxLength(200)]
    public string PrizeName { get; set; } = null!;

    [MaxLength(1000)]
    public string? PrizeDescription { get; set; }
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }

    [Range(1, 1000)]
    public int? RankFrom { get; set; }

    [Range(1, 1000)]
    public int? RankTo { get; set; }
    public List<CreatePrizeRewardDto> Rewards { get; set; } = new List<CreatePrizeRewardDto>();
}

public class BaseResponse<T>

{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}

public class PrizeAwardDto
{
    public Guid PrizeAwardId { get; set; }
    public Guid PrizeId { get; set; }
    public string PrizeName { get; set; } = string.Empty;
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public Guid CompetitionId { get; set; }
    public Guid? SubmissionId { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public Guid? TeamId { get; set; }
    public string? TeamName { get; set; }
    public DateTime AwardedAt { get; set; }
    public Guid? AwardedByUserId { get; set; }
    public string? AwardedByUserName { get; set; }
    public string? AwardNote { get; set; }
    public Guid? MediaId { get; set; }
    public string? MediaUrl { get; set; }
    public bool IsAwarded { get; set; }
}

public class ConfirmAwardDto
{
    public Guid CompetitionId { get; set; }
    public Guid AwardedByUserId { get; set; }
    public string? AwardNote { get; set; }
    public Guid? MediaId { get; set; }
    public bool IsAwarded { get; set; }
}

public class UpdatePrizeAwardMediaDto
{
    public Guid? MediaId { get; set; }
}