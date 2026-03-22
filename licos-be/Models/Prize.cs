using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Prize
{
    public Guid PrizeId { get; set; }

    public Guid CompetitionId { get; set; }

    public string PrizeName { get; set; } = null!;

    public string? PrizeDescription { get; set; }

    public decimal? MonetaryValue { get; set; }

    public Guid? CertificateTemplateId { get; set; }

    public int? RankFrom { get; set; }

    public int? RankTo { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual CertificateTemplate? CertificateTemplate { get; set; }

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PrizeReward> Rewards { get; set; } = new List<PrizeReward>();
}
