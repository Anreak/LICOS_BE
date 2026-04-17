using FluentAssertions;
using licos_be.DTOs.Auth;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test;

public class NO_05_ProfileServiceUpdateProfileTests
{
    [Fact]
    public async Task UpdateProfileAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userRepositoryMock = new Mock<IUserRepository>();
        var mediaServiceMock = new Mock<IMediaService>();
        await using var context = CreateContext();
        var service = new ProfileService(userRepositoryMock.Object, mediaServiceMock.Object, context);
        var userId = Guid.NewGuid();
        var dto = new UpdateProfileDto("Name", "email@test.com", "0123", true);

        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync((User?)null);

        // Act
        Func<Task> act = async () => await service.UpdateProfileAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<KeyNotFoundException>();
        exception.Which.Message.Should().Be("Không tìm thấy người dùng.");

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
        userRepositoryMock.Verify(x => x.UpdateUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task UpdateProfileAsync_WithUpdatableFields_UpdatesUserAndReturnsOnlineProfile()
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
            FullName = "Old Name",
            Email = "OLD@EMAIL.COM",
            Contact = "old-contact",
            IsContactPublic = false,
            Status = "ACTIVE"
        };

        user.UserSystemRoleUsers =
        [
            new UserSystemRole
            {
                IsActive = true,
                Role = new SystemRole { RoleName = "Mentor", RoleCode = "MENTOR" }
            },
            new UserSystemRole
            {
                IsActive = false,
                Role = new SystemRole { RoleName = "Judge", RoleCode = "JUDGE" }
            }
        ];

        var dto = new UpdateProfileDto("  New Name  ", "  New.Email@Example.COM  ", "   ", true);

        context.Sessions.Add(new Session
        {
            SessionId = Guid.NewGuid(),
            UserId = userId,
            RefreshTokenHash = "token",
            TokenVersion = 1,
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        });
        await context.SaveChangesAsync();

        User? updatedUser = null;
        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync(user);
        userRepositoryMock
            .Setup(x => x.UpdateUserAsync(It.IsAny<User>()))
            .Callback<User>(u => updatedUser = u)
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.UpdateProfileAsync(userId, dto);

        // Assert
        updatedUser.Should().NotBeNull();
        updatedUser!.FullName.Should().Be("New Name");
        updatedUser.Email.Should().Be("new.email@example.com");
        updatedUser.Contact.Should().BeEmpty();
        updatedUser.IsContactPublic.Should().BeTrue();

        result.UserId.Should().Be(userId);
        result.FullName.Should().Be("New Name");
        result.Email.Should().Be("new.email@example.com");
        result.Contact.Should().BeEmpty();
        result.IsContactPublic.Should().BeTrue();
        result.IsOnline.Should().BeTrue();
        result.Roles.Should().BeEquivalentTo(["Mentor"]);

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
        userRepositoryMock.Verify(x => x.UpdateUserAsync(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProfileAsync_WhitespaceAndNullFields_KeepsOriginalValuesAndReturnsOfflineProfile()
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
            FullName = "Existing Name",
            Email = "existing@example.com",
            Contact = "existing-contact",
            IsContactPublic = true,
            Status = "ACTIVE"
        };

        user.UserSystemRoleUsers =
        [
            new UserSystemRole
            {
                IsActive = true,
                Role = new SystemRole { RoleName = "Member", RoleCode = "MEMBER" }
            }
        ];

        var dto = new UpdateProfileDto("   ", null, null, false);

        User? updatedUser = null;
        userRepositoryMock
            .Setup(x => x.GetUserWithRolesAsync(userId))
            .ReturnsAsync(user);
        userRepositoryMock
            .Setup(x => x.UpdateUserAsync(It.IsAny<User>()))
            .Callback<User>(u => updatedUser = u)
            .Returns(Task.CompletedTask);

        // Act
        var result = await service.UpdateProfileAsync(userId, dto);

        // Assert
        updatedUser.Should().NotBeNull();
        updatedUser!.FullName.Should().Be("Existing Name");
        updatedUser.Email.Should().Be("existing@example.com");
        updatedUser.Contact.Should().Be("existing-contact");
        updatedUser.IsContactPublic.Should().BeFalse();

        result.FullName.Should().Be("Existing Name");
        result.Email.Should().Be("existing@example.com");
        result.Contact.Should().Be("existing-contact");
        result.IsContactPublic.Should().BeFalse();
        result.IsOnline.Should().BeFalse();
        result.Roles.Should().BeEquivalentTo(["Member"]);

        userRepositoryMock.Verify(x => x.GetUserWithRolesAsync(userId), Times.Once);
        userRepositoryMock.Verify(x => x.UpdateUserAsync(It.IsAny<User>()), Times.Once);
    }

    private static LicosDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;

        return new LicosDbContext(options);
    }
}
