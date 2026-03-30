using licos_be.DTOs.Auth;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public class ProfileService : IProfileService
{
    private readonly IUserRepository _userRepository;
    private readonly IMediaService _mediaService;
    private readonly LicosDbContext _context;

    public ProfileService(IUserRepository userRepository, IMediaService mediaService, LicosDbContext context)
    {
        _userRepository = userRepository;
        _mediaService = mediaService;
        _context = context;
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId)
    {
        var user = await _userRepository.GetUserWithRolesAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        var onlineThreshold = DateTime.UtcNow.AddMinutes(-15);
        var isOnline = await _context.Sessions
            .AnyAsync(s => s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > DateTime.UtcNow
                          && s.LastSeenAt >= onlineThreshold);

        return MapToDto(user, isOnline);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        var user = await _userRepository.GetUserWithRolesAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        if (!string.IsNullOrWhiteSpace(dto.FullName))
            user.FullName = dto.FullName.Trim();

        if (!string.IsNullOrWhiteSpace(dto.Email))
            user.Email = dto.Email.Trim().ToLowerInvariant();

        // Contact can be set to empty string intentionally
        if (dto.Contact is not null)
            user.Contact = dto.Contact.Trim();

        user.IsContactPublic = dto.IsContactPublic;

        await _userRepository.UpdateUserAsync(user);

        var onlineThreshold = DateTime.UtcNow.AddMinutes(-15);
        var isOnline = await _context.Sessions
            .AnyAsync(s => s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > DateTime.UtcNow
                          && s.LastSeenAt >= onlineThreshold);

        return MapToDto(user, isOnline);
    }

    public async Task<string> UploadBackgroundAsync(Guid userId, IFormFile file)
    {
        var user = await _userRepository.GetUserWithRolesAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        var uploadResult = await _mediaService.UploadImageAsync(file);

        var media = new Media
        {
            MediaId = Guid.NewGuid(),
            Url = uploadResult.Url,
            Type = "Image",
            CloudinaryPublicId = uploadResult.PublicId,
            UploadedAt = DateTime.UtcNow
        };

        _context.Media.Add(media);

        user.AvatarMediaId = media.MediaId;
        user.AvatarMedia = null; // Prevent EF from mis-tracking as Modified

        await _userRepository.UpdateUserAsync(user);

        return media.Url;
    }

    private static UserProfileDto MapToDto(User user, bool isOnline)
    {
        var roles = user.UserSystemRoleUsers
            .Where(ur => ur.IsActive)
            .Select(ur => ur.Role.RoleName)
            .ToList();

        return new UserProfileDto(
            user.UserId,
            user.Email,
            user.FullName,
            user.AvatarUrl,
            user.AvatarMedia?.Url,
            user.Status,
            user.Contact,
            isOnline,
            user.IsContactPublic,
            roles);
    }
}
