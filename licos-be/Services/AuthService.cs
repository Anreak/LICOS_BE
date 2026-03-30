using System.Security.Cryptography;
using System.Text;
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
    private readonly IConfiguration _config;
    private readonly INotificationService _notificationService;


    public AuthService(
        LicosDbContext db,
        IGoogleTokenVerifier googleVerifier,
        ITokenService tokenService,
        IConfiguration config,
        INotificationService notificationService)
    {
        _db = db;
        _googleVerifier = googleVerifier;
        _tokenService = tokenService;
        _config = config;
        _notificationService = notificationService;
    }

    // ───────── Google Login ─────────
    public async Task<LoginResponseDto> LoginWithGoogleAsync(
        string idToken, string? clientIp, string? userAgent)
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

        // 2) Not in DB => create PENDING user + assign MEMBER role, then reject
        if (user == null)
        {
            user = new User
            {
                UserId = Guid.NewGuid(),
                Email = emailNorm,
                FullName = string.IsNullOrWhiteSpace(g.Name) ? emailNorm : g.Name!,
                AvatarUrl = g.Picture,
                Status = "PENDING",
                CreatedAt = DateTime.UtcNow,
                GoogleSub = g.Sub,
            };
            _db.Users.Add(user);

            // Assign default MEMBER role
            await AssignDefaultRoleAsync(user.UserId);
            await _db.SaveChangesAsync();

            // UC-46
            await _notificationService.NotifyAdminsNewAccessRequestAsync(user);

            throw new UnauthorizedAccessException("Access request submitted. Waiting for admin approval.");
        }

        // 3) Exists but not ACTIVE => block
        if (!string.Equals(user.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            var msg = user.Status switch
            {
                "PROHIBITED" => "Your account has been prohibited. Please contact the administrator.",
                "REJECTED"   => "Your access request has been rejected.",
                "PENDING"    => "Your access request is pending. Waiting for admin approval.",
                _            => $"Your access status is '{user.Status}'. You are not allowed to login."
            };
            throw new UnauthorizedAccessException(msg);
        }

        // 4) ACTIVE => bind/check GoogleSub
        if (string.IsNullOrWhiteSpace(user.GoogleSub))
        {
            user.GoogleSub = g.Sub;
        }
        else if (!string.Equals(user.GoogleSub, g.Sub, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Google account does not match the approved identity.");
        }

        // 5) Sync profile
        if (string.IsNullOrWhiteSpace(user.FullName))
        {
            if (!string.IsNullOrWhiteSpace(g.Name))
                user.FullName = g.Name!;
            else
                user.FullName = user.Email;
        }

        user.AvatarUrl = g.Picture;
        user.Email = emailNorm;

        await _db.SaveChangesAsync();

        // 6) Get roles from UserSystemRoles
        var roleCodes = await GetUserRoleCodesAsync(user.UserId);

        // 7) Create tokens + session
        var (accessToken, expiresAt) = _tokenService.CreateAccessToken(user, roleCodes);
        var refreshToken = _tokenService.GenerateRefreshToken();

        await CreateSessionAsync(user.UserId, refreshToken, clientIp, userAgent);

        return new LoginResponseDto(accessToken, expiresAt, refreshToken, roleCodes);
    }

    // ───────── Refresh ─────────
    public async Task<LoginResponseDto> RefreshAsync(
        string refreshToken, string? clientIp, string? userAgent)
    {
        var hash = HashToken(refreshToken);

        // Find active session by current hash OR previous hash (grace window)
        var session = await _db.Sessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s =>
                (s.RefreshTokenHash == hash || s.PreviousRefreshTokenHash == hash)
                && s.RevokedAt == null
                && s.ExpiresAt > DateTime.UtcNow);

        if (session == null)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        // If the previous hash was used, it means the token was already rotated
        // This could indicate token theft => revoke everything for this user
        if (session.RefreshTokenHash != hash && session.PreviousRefreshTokenHash == hash)
        {
            session.RevokedAt = DateTime.UtcNow;
            session.RevokeReason = "REUSE_DETECTED";
            await _db.SaveChangesAsync();
            throw new UnauthorizedAccessException("Refresh token reuse detected. Session revoked for security.");
        }

        // Rotate: generate new refresh token
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        var newHash = HashToken(newRefreshToken);

        session.PreviousRefreshTokenHash = session.RefreshTokenHash;
        session.RefreshTokenHash = newHash;
        session.TokenVersion += 1;
        session.LastSeenAt = DateTime.UtcNow;
        session.ClientIp = clientIp;
        session.UserAgent = userAgent;

        await _db.SaveChangesAsync();

        var user = session.User;
        var roleCodes = await GetUserRoleCodesAsync(user.UserId);
        var (accessToken, expiresAt) = _tokenService.CreateAccessToken(user, roleCodes);

        return new LoginResponseDto(accessToken, expiresAt, newRefreshToken, roleCodes);
    }

    // ───────── Logout ─────────
    public async Task LogoutAsync(Guid userId, string refreshToken)
    {
        var hash = HashToken(refreshToken);

        // Fetch all active sessions for this user (logs them out of all devices/ghost sessions)
        var sessions = await _db.Sessions
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .ToListAsync();

        if (sessions.Any())
        {
            var now = DateTime.UtcNow;
            foreach (var session in sessions)
            {
                session.RevokedAt = now;
                session.RevokeReason = session.RefreshTokenHash == hash ? "USER_LOGOUT" : "USER_LOGGED_OUT_ALL";
            }
            await _db.SaveChangesAsync();
        }
    }

    // ───────── Helpers ─────────

    private async Task<List<string>> GetUserRoleCodesAsync(Guid userId)
    {
        return await _db.UserSystemRoles
            .Where(ur => ur.UserId == userId && ur.IsActive)
            .Include(ur => ur.Role)
            .Select(ur => ur.Role.RoleCode)
            .ToListAsync();
    }

    private async Task AssignDefaultRoleAsync(Guid userId)
    {
        var memberRole = await _db.SystemRoles
            .FirstOrDefaultAsync(r => r.RoleCode == "MEMBER");

        if (memberRole == null)
        {
            // Seed the MEMBER role if it doesn't exist yet
            memberRole = new SystemRole
            {
                RoleId = Guid.NewGuid(),
                RoleCode = "MEMBER",
                RoleName = "Member",
                IsAssignable = true,
                CreatedAt = DateTime.UtcNow,
            };
            _db.SystemRoles.Add(memberRole);
        }

        _db.UserSystemRoles.Add(new UserSystemRole
        {
            UserSystemRoleId = Guid.NewGuid(),
            UserId = userId,
            RoleId = memberRole.RoleId,
            GrantedAt = DateTime.UtcNow,
            IsActive = true,
        });
    }

    private async Task CreateSessionAsync(
        Guid userId, string refreshToken, string? clientIp, string? userAgent)
    {
        var refreshDays = int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7");

        _db.Sessions.Add(new Session
        {
            SessionId = Guid.NewGuid(),
            UserId = userId,
            RefreshTokenHash = HashToken(refreshToken),
            TokenVersion = 1,
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            ClientIp = clientIp,
            UserAgent = userAgent,
        });

        await _db.SaveChangesAsync();
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
    }
}
