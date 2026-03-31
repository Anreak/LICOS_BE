namespace licos_be.DTOs.Auth;

public record UserProfileDto(
    Guid UserId,
    string Email,
    string? FullName,
    string? AvatarUrl,
    string? BackgroundUrl,
    string Status,
    string? Contact,
    bool IsOnline,
    bool IsContactPublic,
    List<string> Roles);
