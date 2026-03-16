using licos_be.DTOs.Auth;

namespace licos_be.Interfaces.IServices;

public interface IAuthService
{
    Task<LoginResponseDto> LoginWithGoogleAsync(string idToken, string? clientIp, string? userAgent);
    Task<LoginResponseDto> RefreshAsync(string refreshToken, string? clientIp, string? userAgent);
    Task LogoutAsync(Guid userId, string refreshToken);
}