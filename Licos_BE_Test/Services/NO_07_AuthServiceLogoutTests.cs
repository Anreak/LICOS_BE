using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Licos_BE_Test;

public class NO_07_AuthServiceLogoutTests
{
    [Fact]
    public async Task LogoutAsync_NoActiveSessions_DoesNotModifyAnySession()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();

        var activeToken = "active-token";
        var activeHash = ComputeHash(activeToken);

        dbContext.Sessions.Add(new Session
        {
            SessionId = Guid.NewGuid(),
            UserId = userId,
            RefreshTokenHash = activeHash,
            TokenVersion = 1,
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            LastSeenAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            RevokedAt = DateTime.UtcNow.AddMinutes(-10),
            RevokeReason = "ALREADY_REVOKED",
            RowVersion = new byte[8]
        });

        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);

        // Act
        await service.LogoutAsync(userId, activeToken);

        // Assert
        var sessions = await dbContext.Sessions.Where(s => s.UserId == userId).ToListAsync();
        sessions.Should().HaveCount(1);
        sessions[0].RevokeReason.Should().Be("ALREADY_REVOKED");
        sessions[0].RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task LogoutAsync_ActiveSessionsExist_RevokesAllSessionsForUser()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var providedRefreshToken = "target-refresh-token";
        var providedHash = ComputeHash(providedRefreshToken);

        var matchingSessionId = Guid.NewGuid();
        var anotherActiveSessionId = Guid.NewGuid();
        var otherUserSessionId = Guid.NewGuid();

        dbContext.Sessions.AddRange(
            new Session
            {
                SessionId = matchingSessionId,
                UserId = userId,
                RefreshTokenHash = providedHash,
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow.AddHours(-5),
                LastSeenAt = DateTime.UtcNow.AddHours(-1),
                ExpiresAt = DateTime.UtcNow.AddDays(10),
                RowVersion = new byte[8]
            },
            new Session
            {
                SessionId = anotherActiveSessionId,
                UserId = userId,
                RefreshTokenHash = ComputeHash("different-token"),
                TokenVersion = 2,
                CreatedAt = DateTime.UtcNow.AddHours(-8),
                LastSeenAt = DateTime.UtcNow.AddHours(-2),
                ExpiresAt = DateTime.UtcNow.AddDays(4),
                RowVersion = new byte[8]
            },
            new Session
            {
                SessionId = otherUserSessionId,
                UserId = otherUserId,
                RefreshTokenHash = ComputeHash("other-user-token"),
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow.AddHours(-3),
                LastSeenAt = DateTime.UtcNow.AddHours(-1),
                ExpiresAt = DateTime.UtcNow.AddDays(3),
                RowVersion = new byte[8]
            });

        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);

        // Act
        await service.LogoutAsync(userId, providedRefreshToken);

        // Assert
        var matchingSession = await dbContext.Sessions.SingleAsync(s => s.SessionId == matchingSessionId);
        matchingSession.RevokedAt.Should().NotBeNull();
        matchingSession.RevokeReason.Should().Be("USER_LOGOUT");

        var anotherActiveSession = await dbContext.Sessions.SingleAsync(s => s.SessionId == anotherActiveSessionId);
        anotherActiveSession.RevokedAt.Should().NotBeNull();
        anotherActiveSession.RevokeReason.Should().Be("USER_LOGGED_OUT_ALL");

        var otherUserSession = await dbContext.Sessions.SingleAsync(s => s.SessionId == otherUserSessionId);
        otherUserSession.RevokedAt.Should().BeNull();
        otherUserSession.RevokeReason.Should().BeNull();

        matchingSession.RevokedAt.Should().Be(anotherActiveSession.RevokedAt);
    }

    [Fact]
    public async Task LogoutAsync_UserHasActiveAndRevokedSessions_OnlyActiveSessionsAreUpdated()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();

        var providedRefreshToken = "logout-token";
        var activeSessionId = Guid.NewGuid();
        var revokedSessionId = Guid.NewGuid();
        var alreadyRevokedAt = DateTime.UtcNow.AddDays(-1);

        dbContext.Sessions.AddRange(
            new Session
            {
                SessionId = activeSessionId,
                UserId = userId,
                RefreshTokenHash = ComputeHash("another-active-token"),
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow.AddHours(-4),
                LastSeenAt = DateTime.UtcNow.AddHours(-2),
                ExpiresAt = DateTime.UtcNow.AddDays(8),
                RowVersion = new byte[8]
            },
            new Session
            {
                SessionId = revokedSessionId,
                UserId = userId,
                RefreshTokenHash = ComputeHash(providedRefreshToken),
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow.AddHours(-6),
                LastSeenAt = DateTime.UtcNow.AddHours(-3),
                ExpiresAt = DateTime.UtcNow.AddDays(6),
                RevokedAt = alreadyRevokedAt,
                RevokeReason = "MANUAL_REVOKE",
                RowVersion = new byte[8]
            });

        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);

        // Act
        await service.LogoutAsync(userId, providedRefreshToken);

        // Assert
        var activeSession = await dbContext.Sessions.SingleAsync(s => s.SessionId == activeSessionId);
        activeSession.RevokedAt.Should().NotBeNull();
        activeSession.RevokeReason.Should().Be("USER_LOGGED_OUT_ALL");

        var revokedSession = await dbContext.Sessions.SingleAsync(s => s.SessionId == revokedSessionId);
        revokedSession.RevokedAt.Should().Be(alreadyRevokedAt);
        revokedSession.RevokeReason.Should().Be("MANUAL_REVOKE");
    }

    private static LicosDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;

        return new LicosDbContext(options);
    }

    private static AuthService CreateService(LicosDbContext dbContext)
    {
        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:RefreshTokenDays"] = "7"
            })
            .Build();

        return new AuthService(
            dbContext,
            googleVerifierMock.Object,
            tokenServiceMock.Object,
            configuration,
            notificationServiceMock.Object);
    }

    private static string ComputeHash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
    }
}
