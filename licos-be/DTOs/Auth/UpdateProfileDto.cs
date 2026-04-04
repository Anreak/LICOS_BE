namespace licos_be.DTOs.Auth;

public record UpdateProfileDto(
    string? FullName,
    string? Email,
    string? Contact,
    bool IsContactPublic);
