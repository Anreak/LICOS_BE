using licos_be.Models;

namespace licos_be.Interfaces.IServices;

public interface ITokenService
{
    (string token, DateTime expiresAt) CreateAccessToken(User user, List<string> roleCodes, string timeZoneId);
    string GenerateRefreshToken();
}
