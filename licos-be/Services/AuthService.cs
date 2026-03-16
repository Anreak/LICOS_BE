using Microsoft.EntityFrameworkCore;
using licos_be.DTOs.Auth;
using licos_be.Interfaces.IServices;
using licos_be.Models;

namespace licos_be.Services;

public class AuthService : IAuthService
{
    private readonly LicosDbContext _db;
    private readonly IGoogleTokenVerifier _googleVerifier;
    private readonly ITokenService _tokenService;

    public AuthService(LicosDbContext db, IGoogleTokenVerifier googleVerifier, ITokenService tokenService)
    {
        _db = db;
        _googleVerifier = googleVerifier;
        _tokenService = tokenService;
    }

    public async Task<LoginResponseDto> LoginWithGoogleAsync(string idToken)
    {
        var g = await _googleVerifier.VerifyAsync(idToken);

        if (!g.EmailVerified)
            throw new UnauthorizedAccessException("Google email is not verified.");

        var emailNorm = g.Email.Trim().ToLowerInvariant();

        // 1) Find by Email
        var user = await _db.Users
            .Include(u => u.UserSystemRoleUsers.Where(role => role.IsActive))
            .ThenInclude(userRole => userRole.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNorm);

        // 2) Not in DB => create Pending user (đã có dữ liệu Google) rồi chặn
        if (user == null)
        {
            user = new User
            {
                UserId = Guid.NewGuid(),
                Email = emailNorm,
                FullName = string.IsNullOrWhiteSpace(g.Name) ? emailNorm : g.Name!,
                AvatarUrl = g.Picture,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                GoogleSub = g.Sub
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            throw new UnauthorizedAccessException("Access request submitted. Waiting for admin approval.");
        }

        // 3) Exists but not Active => chặn (Pending/Rejected/Locked)
        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException($"Your access status is '{user.Status}'. Waiting for admin approval.");

        // 4) Active => bind/check GoogleSub
        if (string.IsNullOrWhiteSpace(user.GoogleSub))
        {
            user.GoogleSub = g.Sub; // admin whitelist 
        }
        else
        {
            if (!string.Equals(user.GoogleSub, g.Sub, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Google account does not match the approved identity.");
        }

        // 5) Sync profile
        if (!string.IsNullOrWhiteSpace(g.Name))
            user.FullName = g.Name!;
        else if (string.IsNullOrWhiteSpace(user.FullName))
            user.FullName = user.Email;

        user.AvatarUrl = g.Picture;
        user.Email = emailNorm;

        if (user.CreatedAt == null)
            user.CreatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var (token, expiresAt) = _tokenService.CreateAccessToken(user);
        return new LoginResponseDto(token, expiresAt);
    }
}
