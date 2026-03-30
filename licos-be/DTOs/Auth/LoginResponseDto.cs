namespace licos_be.DTOs.Auth;

public record LoginResponseDto(
    string AccessToken,
    DateTime ExpiresAt,
    string RefreshToken,
    List<string> Roles,
    string TimeZoneId);
