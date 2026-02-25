using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Prize
{
    public Guid PrizeId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string? Name { get; set; }

    public string? Type { get; set; }

    public decimal? Value { get; set; }

    public int? Quantity { get; set; }

    public string? ConditionType { get; set; }

    public decimal? ConditionValue { get; set; }

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<RewardClaim> RewardClaims { get; set; } = new List<RewardClaim>();
}
