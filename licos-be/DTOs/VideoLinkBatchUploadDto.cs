namespace licos_be.DTOs;

public class VideoLinkBatchUploadDto
{
    public IEnumerable<string> YoutubeUrls { get; set; } = new List<string>();
}
