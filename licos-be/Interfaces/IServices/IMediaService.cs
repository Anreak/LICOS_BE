using licos_be.DTOs;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace licos_be.Interfaces.Services;

public interface IMediaService
{
    Task<CloudinaryUploadResultDto> UploadImageAsync(IFormFile file);
    Task<CompetitionMediaUploadResultDto> UploadCompetitionMediaAsync(Guid competitionId, IFormFile file);
    Task<IEnumerable<CompetitionMediaUploadResultDto>> UploadCompetitionMediaBatchAsync(Guid competitionId, IEnumerable<IFormFile> files);
}
