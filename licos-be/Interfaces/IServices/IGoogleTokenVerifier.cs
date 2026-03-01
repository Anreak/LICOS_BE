namespace licos_be.Interfaces.IServices;

public interface IGoogleTokenVerifier
{
    Task<GoogleUserInfo> VerifyAsync(string idToken);
}

public record GoogleUserInfo(string Sub, string Email, bool EmailVerified, string? Name, string? Picture);