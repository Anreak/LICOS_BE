using System;
using licos_be.DTOs;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace licos_be.Interfaces.Services;

public interface IMediaService
{
    Task<CloudinaryUploadResultDto> UploadImageAsync(IFormFile file);
    Task<CompetitionMediaUploadResultDto> UploadMediaAsync(IFormFile file);
    Task<CompetitionMediaUploadResultDto> UploadCompetitionMediaAsync(Guid competitionId, IFormFile file, string? type = null);
    Task<CompetitionMediaUploadResultDto> UploadImageStreamAsync(Guid competitionId, Stream stream, string fileName, string? type = null);
    Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionMediaBatchAsync(Guid competitionId, IEnumerable<IFormFile> files, string? type = null);
    Task<CompetitionMediaUploadResultDto> UploadCompetitionVideoLinkAsync(Guid competitionId, string youtubeUrl);
    Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionVideoLinkBatchAsync(Guid competitionId, IEnumerable<string> youtubeUrls);
    Task DeleteCompetitionMediaAsync(Guid mediaId);
    Task DeleteCompetitionMediaBatchAsync(IEnumerable<Guid> mediaIds);
    Task<IEnumerable<CompetitionMediaUploadResultDto>> GetCompetitionMediaAsync(Guid competitionId);
    Task<Stream> GetMediaStreamAsync(string url);
}
