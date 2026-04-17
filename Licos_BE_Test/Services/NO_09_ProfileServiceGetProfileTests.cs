using FluentAssertions;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test;

public class NO_09_ProfileServiceGetProfileTests
{
    [Fact]
    public async Task GetProfileAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userRepositoryMock = new Mock<IUserRepository>();
        var mediaServiceMock = new Mock<IMediaService>();
        await using var context = CreateContext();
        var service = new ProfileService(userRepositoryMock.Object, mediaServiceMock.Object, context);
        var userId = Guid.NewGuid();

        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync((User?)null);

        // Act
        Func<Task> act = async () => await service.GetProfileAsync(userId);

        // Assert
        var exception = await act.Should().ThrowAsync<KeyNotFoundException>();
        exception.Which.Message.Should().Be("Không tìm thấy người dùng.");

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
    }

    [Fact]
    public async Task GetProfileAsync_ActiveSessionExists_ReturnsOnlineProfileDto()
    {
        // Arrange
        var userRepositoryMock = new Mock<IUserRepository>();
        var mediaServiceMock = new Mock<IMediaService>();
        await using var context = CreateContext();
        var service = new ProfileService(userRepositoryMock.Object, mediaServiceMock.Object, context);
        var userId = Guid.NewGuid();

        var user = new User
        {
            UserId = userId,
            Email = "tester@example.com",
            FullName = "Tester",
            AvatarUrl = "avatar-url",
            Contact = "0123456789",
            IsContactPublic = true,
            Status = "ACTIVE"
        };

        user.UserSystemRoleUsers =
        [
            new UserSystemRole
            {
                IsActive = true,
                Role = new SystemRole { RoleName = "Member", RoleCode = "MEMBER" }
            },
            new UserSystemRole
            {
                IsActive = false,
                Role = new SystemRole { RoleName = "Judge", RoleCode = "JUDGE" }
            }
        ];

        context.Sessions.Add(new Session
        {
            SessionId = Guid.NewGuid(),
            UserId = userId,
            RefreshTokenHash = "token",
            TokenVersion = 1,
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            RevokedAt = null
        });
        await context.SaveChangesAsync();

        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await service.GetProfileAsync(userId);

        // Assert
        result.UserId.Should().Be(userId);
        result.Email.Should().Be("tester@example.com");
        result.FullName.Should().Be("Tester");
        result.AvatarUrl.Should().Be("avatar-url");
        result.Contact.Should().Be("0123456789");
        result.IsContactPublic.Should().BeTrue();
        result.Status.Should().Be("ACTIVE");
        result.IsOnline.Should().BeTrue();
        result.Roles.Should().BeEquivalentTo(["Member"]);

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
    }

    [Fact]
    public async Task GetProfileAsync_OnlyInvalidSessionsExist_ReturnsOfflineProfileDto()
    {
        // Arrange
        var userRepositoryMock = new Mock<IUserRepository>();
        var mediaServiceMock = new Mock<IMediaService>();
        await using var context = CreateContext();
        var service = new ProfileService(userRepositoryMock.Object, mediaServiceMock.Object, context);
        var userId = Guid.NewGuid();

        var user = new User
        {
            UserId = userId,
            Email = "offline@example.com",
            FullName = "Offline User",
            Status = "ACTIVE"
        };

        user.UserSystemRoleUsers =
        [
            new UserSystemRole
            {
                IsActive = true,
                Role = new SystemRole { RoleName = "Mentor", RoleCode = "MENTOR" }
            }
        ];

        context.Sessions.AddRange(
            new Session
            {
                SessionId = Guid.NewGuid(),
                UserId = userId,
                RefreshTokenHash = "revoked-token",
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                RevokedAt = DateTime.UtcNow
            },
            new Session
            {
                SessionId = Guid.NewGuid(),
                UserId = userId,
                RefreshTokenHash = "expired-token",
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
                RevokedAt = null
            },
            new Session
            {
                SessionId = Guid.NewGuid(),
                UserId = userId,
                RefreshTokenHash = "stale-token",
                TokenVersion = 1,
                CreatedAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow.AddMinutes(-16),
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                RevokedAt = null
            });
        await context.SaveChangesAsync();

        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await service.GetProfileAsync(userId);

        // Assert
        result.IsOnline.Should().BeFalse();
        result.Roles.Should().BeEquivalentTo(["Mentor"]);

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
    }


    private static LicosDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;

        return new LicosDbContext(options);
    }
}
