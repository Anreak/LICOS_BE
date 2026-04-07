namespace licos_be.DTOs.Auth;

public record GoogleLoginRequestDto(string IdToken, string? TimeZoneId);
