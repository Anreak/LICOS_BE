using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class PublicPost
{
    public Guid PublicPostId { get; set; }

    public string PostCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Excerpt { get; set; }

    public string ContentHtml { get; set; } = null!;

    public string StatusCode { get; set; } = null!;

    public Guid? CoverMediaId { get; set; }

    public DateTime? PublishedAt { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Medium? CoverMedia { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual Media? CoverMedia { get; set; }

    public virtual User? UpdatedByUser { get; set; }
}
