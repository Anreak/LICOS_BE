using System;

namespace licos_be.Models;

public partial class PrizeReward
{
    public Guid PrizeRewardId { get; set; }

    public Guid PrizeId { get; set; }

    public string RewardTypeCode { get; set; } = null!; 

    public string RewardName { get; set; } = null!;

    public string? Description { get; set; }

    public int Quantity { get; set; }

    public decimal? MonetaryValue { get; set; }

    public Guid? ImageId { get; set; }

    public Guid? CertificateTemplateId { get; set; }

    public virtual Prize Prize { get; set; } = null!;

    public virtual Media? Image { get; set; }

    public virtual CertificateTemplate? CertificateTemplate { get; set; }
}
