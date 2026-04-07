using licos_be.DTOs.Auth;
using Microsoft.AspNetCore.Http;

namespace licos_be.Interfaces.IServices;

public interface IProfileService
{
    Task<UserProfileDto> GetProfileAsync(Guid userId);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
    Task<string> UploadBackgroundAsync(Guid userId, IFormFile file);

    Task<List<UserCompetitionProfileDto>> GetUserCompetitionsAsync(Guid userId);

}
