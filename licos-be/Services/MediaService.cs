using licos_be.Constants;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using licos_be.Configuration;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.IO;
using System.Linq;

namespace licos_be.Services;

public class MediaService : IMediaService
{
    private readonly Cloudinary _cloudinary;
    private readonly LicosDbContext _dbContext;
    private const int MaxBatchUploadFiles = 55;
    private static readonly HttpClient _httpClient = new HttpClient();
    private static readonly Regex YoutubeRegex = new(
        @"(?:youtu\.be\/|youtube\.com\/(?:embed\/|v\/|watch\?v=|watch\?.+&v=))([\w-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly string[] SupportedGalleryTypes = [
        MediaTypes.GalleryImage,
        MediaTypes.GalleryVideo,
        "image",
        "video"
    ];

    public MediaService(IOptions<CloudinarySettings> cloudinaryConfig, LicosDbContext dbContext)
    {
        var acc = new Account(
            cloudinaryConfig.Value.CloudName,
            cloudinaryConfig.Value.ApiKey,
            cloudinaryConfig.Value.ApiSecret
        );
        _cloudinary = new Cloudinary(acc);
        _dbContext = dbContext;
    }

    public async Task<CloudinaryUploadResultDto> UploadImageAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("Tập tin trống.");
        }

        if (file.Length > 2 * 1024 * 1024)
        {
            throw new ArgumentException("Kích thước tập tin vượt quá giới hạn 2MB.");
        }

        var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(fileExtension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Loại tập tin không hợp lệ. Chỉ cho phép các định dạng: .png, .jpg, .jpeg.");
        }

        var uploadResult = new ImageUploadResult();

        using (var stream = file.OpenReadStream())
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream)
                // Removed Incoming Transformation: Frontend already compresses to 1920px bounding box
                // This eliminates the synchronous block on Cloudinary's side parsing large formats.
            };

            uploadResult = await _cloudinary.UploadAsync(uploadParams);
        }

        if (uploadResult.Error != null)
        {
            throw new Exception($"Tải lên Cloudinary thất bại: {uploadResult.Error.Message}");
        }

        return new CloudinaryUploadResultDto
        {
            Url = uploadResult.SecureUrl.AbsoluteUri,
            PublicId = uploadResult.PublicId
        };
    }
    public async Task<CompetitionMediaUploadResultDto> UploadMediaAsync(IFormFile file)
    {
        var cloudinaryResult = await UploadImageAsync(file);
        var media = new Media
        {
            Url = cloudinaryResult.Url,
            Type = "image",
            CloudinaryPublicId = cloudinaryResult.PublicId,
            UploadedAt = DateTime.UtcNow
        };

        await _dbContext.Media.AddAsync(media);
        await _dbContext.SaveChangesAsync();

        return new CompetitionMediaUploadResultDto
        {
            MediaId = media.MediaId,
            Url = media.Url
        };
    }


    public async Task<CompetitionMediaUploadResultDto> UploadCompetitionMediaAsync(Guid competitionId, IFormFile file, string? type = null)
    {
        // Verify competition exists
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        }

        // Upload to Cloudinary
        var cloudinaryResult = await UploadImageAsync(file);

        // Create new Media entry
        var media = new Media
        {
            CompetitionId = competitionId,
            Url = cloudinaryResult.Url,
            Type = type ?? MediaTypes.GalleryImage,
            CloudinaryPublicId = cloudinaryResult.PublicId,
            UploadedAt = DateTime.UtcNow
        };

        await _dbContext.Media.AddAsync(media);
        await _dbContext.SaveChangesAsync();

        return new CompetitionMediaUploadResultDto
        {
            MediaId = media.MediaId,
            Url = media.Url,
            ThumbnailUrl = GenerateThumbnailUrl(media.Url, media.Type),
            Type = media.Type,
            UploadedAt = media.UploadedAt ?? DateTime.UtcNow
        };
    }

    public async Task<CompetitionMediaUploadResultDto> UploadImageStreamAsync(Guid competitionId, Stream stream, string fileName, string? type = null)
    {
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, stream)
        };

        var uploadResult = await _cloudinary.UploadAsync(uploadParams);

        if (uploadResult.Error != null)
        {
            throw new Exception($"Tải lên Cloudinary thất bại: {uploadResult.Error.Message}");
        }

        var media = new Media
        {
            CompetitionId = competitionId,
            Url = uploadResult.SecureUrl.AbsoluteUri,
            Type = type ?? MediaTypes.GalleryImage,
            CloudinaryPublicId = uploadResult.PublicId,
            UploadedAt = DateTime.UtcNow
        };

        await _dbContext.Media.AddAsync(media);
        await _dbContext.SaveChangesAsync();

        return new CompetitionMediaUploadResultDto
        {
            MediaId = media.MediaId,
            Url = media.Url
        };
    }


    public async Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionMediaBatchAsync(Guid competitionId, IEnumerable<IFormFile> files, string? type = null)
    {
        if (files == null)
        {
            return [];
        }

        var fileList = files.ToList();
        
        if (fileList.Count == 0)
        {
            return [];
        }

        if (fileList.Count > MaxBatchUploadFiles)
        {
            throw new ArgumentException($"Tối đa {MaxBatchUploadFiles} tập tin cho mỗi yêu cầu.");
        }

        // Verify competition exists once
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        }

        var uploadedMedia = new ConcurrentBag<(Media Entity, string OriginalFileName)>();

        await Parallel.ForEachAsync(fileList, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (file, ct) =>
        {
            try
            {
                var cloudinaryResult = await UploadImageAsync(file);
                
                uploadedMedia.Add((new Media
                {
                    CompetitionId = competitionId,
                    Url = cloudinaryResult.Url,
                    Type = type ?? MediaTypes.GalleryImage,
                    CloudinaryPublicId = cloudinaryResult.PublicId,
                    UploadedAt = DateTime.UtcNow
                }, file.FileName));
            }
            catch (Exception ex)
            {
                // Log the individual upload failure but DO NOT block the rest of the batch
                Console.WriteLine($"Image batch upload failed for {file.FileName}: {ex.Message}");
            }
        });

        if (uploadedMedia.Any())
        {
            // Save all records to database at once
            await _dbContext.Media.AddRangeAsync(uploadedMedia.Select(m => m.Entity));
            await _dbContext.SaveChangesAsync();
        }

        // Return the DTOs
        return uploadedMedia.Select(m => new CompetitionMediaUploadResultDto
        {
            MediaId = m.Entity.MediaId,
            Url = m.Entity.Url,
            ThumbnailUrl = GenerateThumbnailUrl(m.Entity.Url, m.Entity.Type),
            Type = m.Entity.Type,
            OriginalFileName = m.OriginalFileName,
            UploadedAt = m.Entity.UploadedAt ?? DateTime.UtcNow
        });
    }

    public async Task<CompetitionMediaUploadResultDto> UploadCompetitionVideoLinkAsync(Guid competitionId, string youtubeUrl)
    {
        // Verify competition exists
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        }

        // Validate basic youtube link structure with robust Regex
        if (youtubeUrl.Length > 500 || !YoutubeRegex.IsMatch(youtubeUrl))
        {
            throw new ArgumentException("Đường dẫn YouTube không hợp lệ. Vui lòng cung cấp đường dẫn trực tiếp đến video.");
        }

        // Create new Media entry for video
        var media = new Media
        {
            CompetitionId = competitionId,
            Url = youtubeUrl,
            Type = MediaTypes.GalleryVideo,
            UploadedAt = DateTime.UtcNow
        };

        await _dbContext.Media.AddAsync(media);
        await _dbContext.SaveChangesAsync();

        return new CompetitionMediaUploadResultDto
        {
            MediaId = media.MediaId,
            Url = media.Url,
            ThumbnailUrl = GenerateThumbnailUrl(media.Url, media.Type),
            Type = media.Type,
            UploadedAt = media.UploadedAt ?? DateTime.UtcNow
        };
    }

    public async Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionVideoLinkBatchAsync(Guid competitionId, IEnumerable<string> youtubeUrls)
    {
        if (youtubeUrls == null || !youtubeUrls.Any())
        {
            return [];
        }

        // Verify competition exists
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        }

        var newMediaItems = new List<Media>();

        foreach (var url in youtubeUrls)
        {
            // Validate basic youtube link structure
            if (url.Length > 500 || !YoutubeRegex.IsMatch(url))
            {
                // Skip invalid links silently, or could throw, but for batch skipping is safer
                continue;
            }

            newMediaItems.Add(new Media
            {
                CompetitionId = competitionId,
                Url = url,
                Type = MediaTypes.GalleryVideo,
                UploadedAt = DateTime.UtcNow
            });
        }

        if (newMediaItems.Any())
        {
            await _dbContext.Media.AddRangeAsync(newMediaItems);
            await _dbContext.SaveChangesAsync();
        }

        return newMediaItems.Select(m => new CompetitionMediaUploadResultDto
        {
            MediaId = m.MediaId,
            Url = m.Url,
            ThumbnailUrl = GenerateThumbnailUrl(m.Url, m.Type),
            Type = m.Type,
            UploadedAt = m.UploadedAt ?? DateTime.UtcNow
        });
    }

    public async Task<IEnumerable<CompetitionMediaUploadResultDto>> GetCompetitionMediaAsync(Guid competitionId)
    {
        var mediaList = await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.CompetitionId == competitionId && SupportedGalleryTypes.Contains(m.Type)) // Include old types for backward compatibility
            .OrderByDescending(m => m.UploadedAt)
            .ToListAsync();

        return mediaList.Select(m => new CompetitionMediaUploadResultDto
        {
            MediaId = m.MediaId,
            Url = m.Url,
            ThumbnailUrl = GenerateThumbnailUrl(m.Url, m.Type),
            Type = m.Type,
            UploadedAt = m.UploadedAt ?? DateTime.UtcNow
        });
    }

    public async Task DeleteCompetitionMediaAsync(Guid mediaId)
    {
        var media = await _dbContext.Media.FindAsync(mediaId);
        
        if (media == null)
        {
            throw new KeyNotFoundException("Không tìm thấy phương tiện.");
        }

        // If it's an image and has Cloudinary ID, delete from Cloudinary
        if ((media.Type == MediaTypes.GalleryImage || media.Type == MediaTypes.RewardImage || media.Type == MediaTypes.CertificateImage || media.Type == "image") 
            && !string.IsNullOrEmpty(media.CloudinaryPublicId))
        {
            var deletionParams = new DeletionParams(media.CloudinaryPublicId);
            var deletionResult = await _cloudinary.DestroyAsync(deletionParams);
            
            // Note: you might check deletionResult.Result, e.g., "ok" or "not found"
            if (deletionResult.Result != "ok" && deletionResult.Result != "not found")
            {
                throw new Exception($"Xóa hình ảnh từ Cloudinary thất bại: {deletionResult.Result}");
            }
        }

        _dbContext.Media.Remove(media);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteCompetitionMediaBatchAsync(IEnumerable<Guid> mediaIds)
    {
        if (mediaIds == null || !mediaIds.Any())
        {
            return;
        }

        var mediaIdList = mediaIds.Distinct().ToList();

        var mediaList = await _dbContext.Media
            .Where(m => mediaIdList.Contains(m.MediaId))
            .ToListAsync();

        if (!mediaList.Any())
        {
            return;
        }

        // Parallel Cloudinary Deletion for Images
        var cloudinaryDeletionTasks = new List<Task>();
        foreach (var media in mediaList)
        {
            if ((media.Type == MediaTypes.GalleryImage || media.Type == MediaTypes.RewardImage || media.Type == MediaTypes.CertificateImage || media.Type == "image") 
                && !string.IsNullOrEmpty(media.CloudinaryPublicId))
            {
                cloudinaryDeletionTasks.Add(DeleteCloudinaryImageSafeAsync(media.CloudinaryPublicId));
            }
        }

        if (cloudinaryDeletionTasks.Any())
        {
            await Task.WhenAll(cloudinaryDeletionTasks);
        }

        // DB Deletion (Single transaction)
        _dbContext.Media.RemoveRange(mediaList);
        await _dbContext.SaveChangesAsync();
    }

    private string GenerateThumbnailUrl(string url, string type)
    {
        if (string.IsNullOrEmpty(url)) return string.Empty;

        if (type == MediaTypes.GalleryImage || type == MediaTypes.RewardImage || type == MediaTypes.CertificateImage || type == "image")
        {
            // Inject Cloudinary transformation parameters (e.g., `c_thumb,w_400,h_400`) into the existing `Url`.
            // Example Url: https://res.cloudinary.com/cloud_name/image/upload/v123456789/public_id.jpg
            // Transforming to: https://res.cloudinary.com/cloud_name/image/upload/c_thumb,w_400,h_400/v123456789/public_id.jpg
            
            int uploadIndex = url.IndexOf("/upload/");
            if (uploadIndex > 0)
            {
                return url.Insert(uploadIndex + 8, "c_thumb,w_400,h_400/");
            }
            return url;
        }
        else if (type == MediaTypes.GalleryVideo || type == "video")
        {
            // Extract the YouTube video ID from the `Url`
            string videoId = string.Empty;
            
            // Handle various youtube formats
            var match = YoutubeRegex.Match(url);
            if (match.Success)
            {
                videoId = match.Groups[1].Value;
                return $"https://img.youtube.com/vi/{videoId}/hqdefault.jpg";
            }
        }
        
        return url; // fallback
    }

    private async Task DeleteCloudinaryImageSafeAsync(string publicId)
    {
        var deletionParams = new DeletionParams(publicId);
        var deletionResult = await _cloudinary.DestroyAsync(deletionParams);
        if (deletionResult.Result != "ok" && deletionResult.Result != "not found")
        {
            Console.WriteLine($"Warning: Failed to delete image {publicId} from Cloudinary: {deletionResult.Result}");
        }
    }

    public async Task<Stream> GetMediaStreamAsync(string url)
    {
        if (string.IsNullOrEmpty(url))
        {
            throw new ArgumentException("Đường dẫn không được để trống", nameof(url));
        }

        return await _httpClient.GetStreamAsync(url);
    }
}



