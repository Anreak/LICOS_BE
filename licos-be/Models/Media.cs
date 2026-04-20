using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Media
{
    public Guid MediaId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string Type { get; set; } = null!;

    public string Url { get; set; } = null!;

    public string? CloudinaryPublicId { get; set; }

    public DateTime? UploadedAt { get; set; }

    public virtual ICollection<CertificateTemplate> CertificateTemplates { get; set; } = new List<CertificateTemplate>();

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<Competition> Competitions { get; set; } = new List<Competition>();

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PrizeReward> PrizeRewards { get; set; } = new List<PrizeReward>();

    public virtual ICollection<PublicPost> PublicPosts { get; set; } = new List<PublicPost>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
