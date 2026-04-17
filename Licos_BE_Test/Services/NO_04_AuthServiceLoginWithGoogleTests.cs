using FluentAssertions;
using licos_be.DTOs.Auth;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Licos_BE_Test;

public class NO_04_AuthServiceLoginWithGoogleTests
{
    [Fact]
    public async Task LoginWithGoogleAsync_EmailNotVerified_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("sub-1", "user@example.com", false, "User", "avatar"));

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        Func<Task> act = async () => await service.LoginWithGoogleAsync("id-token", "127.0.0.1", "agent", null);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Email Google chưa được xác minh.");
    }

    [Fact]
    public async Task LoginWithGoogleAsync_UserDoesNotExist_CreatesPendingUserAssignsMemberRoleAndThrows()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("google-sub-1", "  NewUser@Example.com  ", true, null, "avatar-url"));

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        Func<Task> act = async () => await service.LoginWithGoogleAsync("id-token", "10.0.0.1", "browser", "UTC");

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Yêu cầu truy cập đã được gửi. Vui lòng đợi quản trị viên phê duyệt.");

        var createdUser = await dbContext.Users.SingleAsync();
        createdUser.Email.Should().Be("newuser@example.com");
        createdUser.FullName.Should().Be("newuser@example.com");
        createdUser.AvatarUrl.Should().Be("avatar-url");
        createdUser.Status.Should().Be("PENDING");
        createdUser.GoogleSub.Should().Be("google-sub-1");
        createdUser.TimeZoneId.Should().Be("UTC");
        createdUser.TimeZoneUpdatedAt.Should().NotBeNull();

        var memberRole = await dbContext.SystemRoles.SingleAsync();
        memberRole.RoleCode.Should().Be("MEMBER");

        var assignedRole = await dbContext.UserSystemRoles.SingleAsync();
        assignedRole.UserId.Should().Be(createdUser.UserId);
        assignedRole.RoleId.Should().Be(memberRole.RoleId);
        assignedRole.IsActive.Should().BeTrue();

        notificationServiceMock.Verify(x => x.NotifyAdminsNewAccessRequestAsync(It.Is<User>(u => u.UserId == createdUser.UserId)), Times.Once);
        tokenServiceMock.Verify(x => x.CreateAccessToken(It.IsAny<User>(), It.IsAny<List<string>>(), It.IsAny<string>()), Times.Never);
        tokenServiceMock.Verify(x => x.GenerateRefreshToken(), Times.Never);
    }

    [Theory]
    [InlineData("PROHIBITED", "Tài khoản của bạn đã bị cấm. Vui lòng liên hệ quản trị viên.")]
    [InlineData("REJECTED", "Yêu cầu truy cập của bạn đã bị từ chối.")]
    [InlineData("PENDING", "Yêu cầu dự tuyển của bạn đang chờ xử lý. Vui lòng đợi quản trị viên phê duyệt.")]
    [InlineData("ARCHIVED", "Trạng thái truy cập của bạn là 'ARCHIVED'. Bạn không có quyền đăng nhập.")]
    public async Task LoginWithGoogleAsync_UserNotActive_ThrowsMappedMessage(string status, string expectedMessage)
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var user = new User
        {
            UserId = Guid.NewGuid(),
            Email = "blocked@example.com",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("google-sub", "blocked@example.com", true, "Blocked User", "avatar"));

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        Func<Task> act = async () => await service.LoginWithGoogleAsync("id-token", null, null, null);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public async Task LoginWithGoogleAsync_ActiveUserWithDifferentGoogleSub_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var user = new User
        {
            UserId = Guid.NewGuid(),
            Email = "active@example.com",
            Status = "ACTIVE",
            GoogleSub = "stored-sub",
            FullName = "Active User",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("different-sub", "active@example.com", true, "Active User", "avatar"));

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        Func<Task> act = async () => await service.LoginWithGoogleAsync("id-token", null, null, "UTC");

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Tài khoản Google không khớp với danh tính đã được phê duyệt.");
    }

    [Fact]
    public async Task LoginWithGoogleAsync_ActiveUserWithoutGoogleSubAndFullName_UpdatesUserCreatesSessionAndReturnsResponse()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var user = new User
        {
            UserId = userId,
            Email = "active@example.com",
            Status = "ACTIVE",
            GoogleSub = null,
            FullName = null,
            TimeZoneId = null,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };

        var activeRole = new SystemRole
        {
            RoleId = roleId,
            RoleCode = "MEMBER",
            RoleName = "Member",
            IsAssignable = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        dbContext.SystemRoles.Add(activeRole);
        dbContext.UserSystemRoles.Add(new UserSystemRole
        {
            UserSystemRoleId = Guid.NewGuid(),
            UserId = userId,
            RoleId = roleId,
            IsActive = true,
            GrantedAt = DateTime.UtcNow,
            Role = activeRole,
            User = user
        });

        dbContext.UserSystemRoles.Add(new UserSystemRole
        {
            UserSystemRoleId = Guid.NewGuid(),
            UserId = userId,
            RoleId = roleId,
            IsActive = false,
            GrantedAt = DateTime.UtcNow,
            Role = activeRole,
            User = user
        });

        await dbContext.SaveChangesAsync();

        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();
        var expiresAt = DateTime.UtcNow.AddHours(1);

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("new-sub", "  ACTIVE@EXAMPLE.COM ", true, "Google Name", "new-avatar"));

        tokenServiceMock
            .Setup(x => x.CreateAccessToken(It.IsAny<User>(), It.IsAny<List<string>>(), It.IsAny<string>()))
            .Returns(("access-token", expiresAt));
        tokenServiceMock
            .Setup(x => x.GenerateRefreshToken())
            .Returns("refresh-token");

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        var result = await service.LoginWithGoogleAsync("id-token", "192.168.1.8", "unit-test-agent", "UTC");

        // Assert
        result.Should().BeEquivalentTo(new LoginResponseDto(
            "access-token",
            expiresAt,
            "refresh-token",
            new List<string> { "MEMBER" },
            "UTC"));

        var updatedUser = await dbContext.Users.SingleAsync(x => x.UserId == userId);
        updatedUser.GoogleSub.Should().Be("new-sub");
        updatedUser.FullName.Should().Be("Google Name");
        updatedUser.AvatarUrl.Should().Be("new-avatar");
        updatedUser.Email.Should().Be("active@example.com");
        updatedUser.TimeZoneId.Should().Be("UTC");
        updatedUser.TimeZoneUpdatedAt.Should().NotBeNull();

        var createdSession = await dbContext.Sessions.SingleAsync(x => x.UserId == userId);
        createdSession.TokenVersion.Should().Be(1);
        createdSession.ClientIp.Should().Be("192.168.1.8");
        createdSession.UserAgent.Should().Be("unit-test-agent");
        createdSession.RefreshTokenHash.Should().NotBe("refresh-token");

        tokenServiceMock.Verify(x => x.CreateAccessToken(
            It.Is<User>(u => u.UserId == userId),
            It.Is<List<string>>(roles => roles.Count == 1 && roles.Contains("MEMBER")),
            "UTC"), Times.Once);
        tokenServiceMock.Verify(x => x.GenerateRefreshToken(), Times.Once);
    }

    [Fact]
    public async Task LoginWithGoogleAsync_ActiveUserWithoutNameInGoogleProfile_FallsBackToEmailAndKeepsStoredTimeZone()
    {
        // Arrange
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var initialTimeZoneUpdatedAt = DateTime.UtcNow.AddDays(-3);

        var user = new User
        {
            UserId = userId,
            Email = "fallback@example.com",
            Status = "ACTIVE",
            GoogleSub = "existing-sub",
            FullName = "   ",
            TimeZoneId = "UTC",
            TimeZoneUpdatedAt = initialTimeZoneUpdatedAt,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };

        var role = new SystemRole
        {
            RoleId = roleId,
            RoleCode = "JUDGE",
            RoleName = "Judge",
            IsAssignable = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        dbContext.SystemRoles.Add(role);
        dbContext.UserSystemRoles.Add(new UserSystemRole
        {
            UserSystemRoleId = Guid.NewGuid(),
            UserId = userId,
            RoleId = roleId,
            IsActive = true,
            GrantedAt = DateTime.UtcNow,
            Role = role,
            User = user
        });

        await dbContext.SaveChangesAsync();

        var googleVerifierMock = new Mock<IGoogleTokenVerifier>();
        var tokenServiceMock = new Mock<ITokenService>();
        var notificationServiceMock = new Mock<INotificationService>();
        var expiresAt = DateTime.UtcNow.AddHours(2);

        googleVerifierMock
            .Setup(x => x.VerifyAsync("id-token"))
            .ReturnsAsync(new GoogleUserInfo("existing-sub", " FALLBACK@EXAMPLE.COM ", true, "   ", "avatar-2"));

        tokenServiceMock
            .Setup(x => x.CreateAccessToken(It.IsAny<User>(), It.IsAny<List<string>>(), It.IsAny<string>()))
            .Returns(("token-2", expiresAt));
        tokenServiceMock
            .Setup(x => x.GenerateRefreshToken())
            .Returns("refresh-2");

        var service = CreateService(dbContext, googleVerifierMock, tokenServiceMock, notificationServiceMock);

        // Act
        var result = await service.LoginWithGoogleAsync("id-token", null, null, "Pacific Standard Time");

        // Assert
        result.TimeZoneId.Should().Be("UTC");
        result.Roles.Should().BeEquivalentTo("JUDGE");

        var updatedUser = await dbContext.Users.SingleAsync(x => x.UserId == userId);
        updatedUser.FullName.Should().Be("fallback@example.com");
        updatedUser.GoogleSub.Should().Be("existing-sub");
        updatedUser.TimeZoneId.Should().Be("UTC");
        updatedUser.TimeZoneUpdatedAt.Should().Be(initialTimeZoneUpdatedAt);

        tokenServiceMock.Verify(x => x.CreateAccessToken(
            It.Is<User>(u => u.UserId == userId),
            It.Is<List<string>>(roles => roles.Count == 1 && roles.Contains("JUDGE")),
            "UTC"), Times.Once);
    }

    private static LicosDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;

        return new LicosDbContext(options);
    }

    private static AuthService CreateService(
        LicosDbContext dbContext,
        Mock<IGoogleTokenVerifier> googleVerifierMock,
        Mock<ITokenService> tokenServiceMock,
        Mock<INotificationService> notificationServiceMock)
    {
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
}
