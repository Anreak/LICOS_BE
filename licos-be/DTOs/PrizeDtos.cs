namespace licos_be.DTOs;

public class PrizeRewardDto
{
    public Guid PrizeRewardId { get; set; }
    public string RewardTypeCode { get; set; } = null!; // CASH, PHYSICAL, CERTIFICATE
    public string RewardName { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public decimal? MonetaryValue { get; set; }
    public Guid? ImageId { get; set; }
    public string? ImageUrl { get; set; }
    public Guid? CertificateTemplateId { get; set; }
}

public class PrizeDto
{
    public Guid PrizeId { get; set; }
    public Guid CompetitionId { get; set; }
    public string PrizeCode { get; set; } = null!;
    public string PrizeName { get; set; } = null!;
    public string PrizeTypeCode { get; set; } = null!;
    public string? PrizeDescription { get; set; }
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<PrizeRewardDto> Rewards { get; set; } = new List<PrizeRewardDto>();
}

public class CreatePrizeRewardDto
{
    public string RewardTypeCode { get; set; } = null!; 
    public string RewardName { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal? MonetaryValue { get; set; }
    public Guid? ImageId { get; set; }
    public Guid? CertificateTemplateId { get; set; }
}

public class CreatePrizeDto
{
    public Guid CompetitionId { get; set; }
    public string PrizeCode { get; set; } = null!; // Acts as Type (Cash, Cert, Item)
    public string PrizeName { get; set; } = null!;
    public string PrizeTypeCode { get; set; } = null!; // PARTICIPATION, WINNER
    public string? PrizeDescription { get; set; } // Acts as/contains Winning Conditions
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<CreatePrizeRewardDto> Rewards { get; set; } = new List<CreatePrizeRewardDto>();
}

public class UpdatePrizeDto
{
    public string PrizeCode { get; set; } = null!;
    public string PrizeName { get; set; } = null!;
    public string PrizeTypeCode { get; set; } = null!;
    public string? PrizeDescription { get; set; }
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