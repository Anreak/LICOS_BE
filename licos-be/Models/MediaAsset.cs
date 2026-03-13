using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class MediaAsset
{
    public Guid MediaAssetId { get; set; }

    public string AssetTypeCode { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public string StoragePath { get; set; } = null!;

    public string? PublicUrl { get; set; }

    public string? MimeType { get; set; }

    public long? FileSizeBytes { get; set; }

    public Guid? UploadedByUserId { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<CertificateTemplate> CertificateTemplates { get; set; } = new List<CertificateTemplate>();

    public virtual ICollection<PublicPage> PublicPages { get; set; } = new List<PublicPage>();

    public virtual ICollection<PublicPost> PublicPosts { get; set; } = new List<PublicPost>();

    public virtual User? UploadedByUser { get; set; }
}
