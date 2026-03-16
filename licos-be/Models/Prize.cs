using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Prize
{
    public Guid PrizeId { get; set; }

    public Guid CompetitionId { get; set; }

    public string PrizeCode { get; set; } = null!;

    public string PrizeName { get; set; } = null!;

    public string? PrizeDescription { get; set; }

    public string PrizeTargetTypeCode { get; set; } = null!;

    public int? RankFrom { get; set; }

    public int? RankTo { get; set; }

    public int? Quantity { get; set; }

    public decimal? MonetaryValue { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PrizeReward> Rewards { get; set; } = new List<PrizeReward>();
}
