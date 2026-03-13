using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class PublicPage
{
    public Guid PublicPageId { get; set; }

    public string PageCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Summary { get; set; }

    public string BodyHtml { get; set; } = null!;

    public string StatusCode { get; set; } = null!;

    public Guid? CoverMediaAssetId { get; set; }

    public DateTime? PublishedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual MediaAsset? CoverMediaAsset { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual User? UpdatedByUser { get; set; }
}
