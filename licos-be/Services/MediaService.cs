using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using licos_be.Configuration;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace licos_be.Services;

public class MediaService : IMediaService
{
    private readonly Cloudinary _cloudinary;
    private readonly LicosDbContext _dbContext;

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
            throw new ArgumentException("File is empty.");
        }

        if (file.Length > 2 * 1024 * 1024)
        {
            throw new ArgumentException("File size exceeds the 2MB limit.");
        }

        if (!file.ContentType.StartsWith("image/"))
        {
            throw new ArgumentException("Invalid file type. Only images are allowed.");
        }

        var uploadResult = new ImageUploadResult();

        using (var stream = file.OpenReadStream())
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Transformation = new Transformation().Width(1920).Crop("limit").Quality("auto").FetchFormat("auto")
            };

            uploadResult = await _cloudinary.UploadAsync(uploadParams);
        }

        if (uploadResult.Error != null)
        {
            throw new Exception($"Cloudinary upload failed: {uploadResult.Error.Message}");
        }

        return new CloudinaryUploadResultDto
        {
            Url = uploadResult.SecureUrl.AbsoluteUri,
            PublicId = uploadResult.PublicId
        };
    }

    public async Task<CompetitionMediaUploadResultDto> UploadCompetitionMediaAsync(Guid competitionId, IFormFile file)
    {
        // Verify competition exists
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Competition not found.");
        }

        // Upload to Cloudinary
        var cloudinaryResult = await UploadImageAsync(file);

        // Create new CompetitionMedia entry
        var media = new CompetitionMedia
        {
            CompetitionId = competitionId,
            Url = cloudinaryResult.Url,
            Type = "image",
            CloudinaryPublicId = cloudinaryResult.PublicId,
            UploadedAt = DateTime.Now
        };

        await _dbContext.CompetitionMedia.AddAsync(media);
        await _dbContext.SaveChangesAsync();

        return new CompetitionMediaUploadResultDto
        {
            MediaId = media.MediaId,
            Url = media.Url,
            Type = media.Type,
            UploadedAt = media.UploadedAt ?? DateTime.Now
        };
    }

    public async Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionMediaBatchAsync(Guid competitionId, IEnumerable<IFormFile> files)
    {
        if (files == null)
        {
            return Enumerable.Empty<CompetitionMediaUploadResultDto>();
        }

        var fileList = files.ToList();
        
        if (fileList.Count == 0)
        {
            return Enumerable.Empty<CompetitionMediaUploadResultDto>();
        }

        if (fileList.Count > 10)
        {
            throw new ArgumentException("Maximum of 10 files allowed per request.");
        }

        // Verify competition exists once
        var competition = await _dbContext.Competitions.FindAsync(competitionId);
        if (competition == null)
        {
            throw new KeyNotFoundException("Competition not found.");
        }

        var uploadedMedia = new ConcurrentBag<CompetitionMedia>();

        // Upload images concurrently with a max degree of parallelism of 3
        await Parallel.ForEachAsync(fileList, new ParallelOptions { MaxDegreeOfParallelism = 3 }, async (file, ct) =>
        {
            try
            {
                var cloudinaryResult = await UploadImageAsync(file);
                
                uploadedMedia.Add(new CompetitionMedia
                {
                    CompetitionId = competitionId,
                    Url = cloudinaryResult.Url,
                    Type = "image",
                    CloudinaryPublicId = cloudinaryResult.PublicId,
                    UploadedAt = DateTime.Now
                });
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
            await _dbContext.CompetitionMedia.AddRangeAsync(uploadedMedia);
            await _dbContext.SaveChangesAsync();
        }

        // Return the DTOs
        return uploadedMedia.Select(m => new CompetitionMediaUploadResultDto
        {
            MediaId = m.MediaId,
            Url = m.Url,
            Type = m.Type,
            UploadedAt = m.UploadedAt ?? DateTime.Now
        });
    }
}
