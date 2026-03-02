using Google.Apis.Auth;
using licos_be.Interfaces.IServices;
using Microsoft.Extensions.Configuration;

namespace licos_be.Services;

public class GoogleTokenVerifier : IGoogleTokenVerifier
{
    private readonly IConfiguration _config;

    public GoogleTokenVerifier(IConfiguration config)
    {
        _config = config;
    }

    public async Task<GoogleUserInfo> VerifyAsync(string idToken)
    {
        var clientId = _config["GoogleAuth:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("GoogleAuth:ClientId is missing in appsettings.json");

        var settings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = new[] { clientId },
          
            IssuedAtClockTolerance = TimeSpan.FromMinutes(5)
        };

        var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);

        return new GoogleUserInfo(
            Sub: payload.Subject,
            Email: payload.Email,
            EmailVerified: payload.EmailVerified,
            Name: payload.Name,
            Picture: payload.Picture
        );
    }
}   