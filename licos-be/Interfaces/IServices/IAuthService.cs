using licos_be.DTOs.Auth;

namespace licos_be.Interfaces.IServices;

public interface IAuthService
{
    Task<LoginResponseDto> LoginWithGoogleAsync(string idToken);
}