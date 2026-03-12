using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs;

public class VideoLinkUploadDto
{
    [Required]
    [Url]
    public string YoutubeUrl { get; set; } = string.Empty;
}
