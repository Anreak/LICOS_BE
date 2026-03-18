namespace licos_be.DTOs;

public class PrizeRewardDto
{
    public Guid PrizeRewardId { get; set; }
    public string RewardName { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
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
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<PrizeRewardDto> Rewards { get; set; } = new List<PrizeRewardDto>();
}

public class CreatePrizeRewardDto
{
    public string RewardName { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; } = 1;
    public Guid? ImageId { get; set; }
}

public class CreatePrizeDto
{
    public Guid CompetitionId { get; set; }
    public string PrizeName { get; set; } = null!;
    public string? PrizeDescription { get; set; } // Acts as/contains Winning Conditions
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<CreatePrizeRewardDto> Rewards { get; set; } = new List<CreatePrizeRewardDto>();
}

public class UpdatePrizeDto
{
    public string PrizeName { get; set; } = null!;
    public string? PrizeDescription { get; set; }
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<CreatePrizeRewardDto> Rewards { get; set; } = new List<CreatePrizeRewardDto>();
}

public class BaseResponse<T>

{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}