namespace licos_be.DTOs.Auth;

public sealed class UpdateTimeZoneRequestDto
{
    public string? TimeZoneId { get; init; }
}

public sealed class UserTimeZoneResponseDto
{
    public required string TimeZoneId { get; init; }
}
