using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using licos_be.Controllers;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_55_UserControllerAllMembersTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task AllMembers_DefaultRequest_ExcludesCurrentUserAndInactiveUsers_AndCalculatesOnlineStatus()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var currentUserId = Guid.NewGuid();
        var onlineUserId = Guid.NewGuid();
        var offlineUserId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var context = new LicosDbContext(options);
        context.Users.AddRange(
            MakeUser(currentUserId, "current@example.com", "Current User", "ACTIVE", now.AddDays(-5)),
            MakeUser(onlineUserId, "online@example.com", "Online User", "ACTIVE", now.AddDays(-1)),
            MakeUser(offlineUserId, "offline@example.com", "Offline User", "ACTIVE", now.AddDays(-2)),
            MakeUser(Guid.NewGuid(), "inactive@example.com", "Inactive User", "PENDING", now.AddDays(-3)));

        context.Sessions.AddRange(
            new Session
            {
                SessionId = Guid.NewGuid(),
                UserId = onlineUserId,
                RefreshTokenHash = "token-1",
                TokenVersion = 1,
                CreatedAt = now.AddHours(-1),
                LastSeenAt = now.AddMinutes(-2),
                ExpiresAt = now.AddHours(1),
                RowVersion = new byte[8]
            },
            new Session
            {
                SessionId = Guid.NewGuid(),
                UserId = offlineUserId,
                RefreshTokenHash = "token-2",
                TokenVersion = 1,
                CreatedAt = now.AddHours(-3),
                LastSeenAt = now.AddMinutes(-20),
                ExpiresAt = now.AddHours(1),
                RowVersion = new byte[8]
            });

        await context.SaveChangesAsync();

        var controller = CreateController(context, currentUserId);

        // Act
        var actionResult = await controller.AllMembers(null, null, null, 1, 18);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var json = JsonSerializer.Serialize(okResult.Value);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.GetProperty("totalCount").GetInt32().Should().Be(2);
        root.GetProperty("totalPages").GetInt32().Should().Be(1);
        root.GetProperty("currentPage").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(18);

        var items = root.GetProperty("items");
        items.GetArrayLength().Should().Be(2);

        var first = items[0];
        first.GetProperty("UserId").GetGuid().Should().Be(onlineUserId);
        first.GetProperty("IsOnline").GetBoolean().Should().BeTrue();

        var second = items[1];
        second.GetProperty("UserId").GetGuid().Should().Be(offlineUserId);
        second.GetProperty("IsOnline").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task AllMembers_SearchAndDateFilter_ReturnsOnlyMatchingUsers()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var currentUserId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var context = new LicosDbContext(options);
        context.Users.AddRange(
            MakeUser(currentUserId, "me@example.com", "Me", "ACTIVE", now.AddDays(-10)),
            MakeUser(Guid.NewGuid(), "alpha@example.com", "Alpha User", "ACTIVE", now.AddDays(-2)),
            MakeUser(Guid.NewGuid(), "beta@example.com", "Beta User", "ACTIVE", now.AddDays(-2)),
            MakeUser(Guid.NewGuid(), "alpha-old@example.com", "Alpha Old", "ACTIVE", now.AddDays(-20)));
        await context.SaveChangesAsync();

        var controller = CreateController(context, currentUserId);
        var fromDate = now.AddDays(-5);
        var toDate = now.AddDays(-1);

        // Act
        var actionResult = await controller.AllMembers(" alpha ", fromDate, toDate, 1, 18);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var json = JsonSerializer.Serialize(okResult.Value);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.GetProperty("totalCount").GetInt32().Should().Be(1);
        var items = root.GetProperty("items");
        items.GetArrayLength().Should().Be(1);
        items[0].GetProperty("Email").GetString().Should().Be("alpha@example.com");
    }

    [Fact]
    public async Task AllMembers_InvalidPagingInput_NormalizesPageAndPageSize()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var currentUserId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var context = new LicosDbContext(options);
        context.Users.AddRange(
            MakeUser(currentUserId, "me@example.com", "Me", "ACTIVE", now),
            MakeUser(Guid.NewGuid(), "u1@example.com", "U1", "ACTIVE", now.AddMinutes(-1)));
        await context.SaveChangesAsync();

        var controller = CreateController(context, currentUserId);

        // Act
        var actionResult = await controller.AllMembers(null, null, null, 0, 1000);

        // Assert
        var okResult = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var json = JsonSerializer.Serialize(okResult.Value);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.GetProperty("currentPage").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(100);
    }

    private static UserController CreateController(LicosDbContext context, Guid currentUserId)
    {
        var controller = new UserController(
            new Mock<ITeamService>().Object,
            new Mock<IProfileService>().Object,
            context);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, currentUserId.ToString())],
                    "TestAuth"))
            }
        };

        return controller;
    }

    private static User MakeUser(Guid userId, string email, string? fullName, string status, DateTime createdAt)
    {
        return new User
        {
            UserId = userId,
            Email = email,
            FullName = fullName,
            Status = status,
            CreatedAt = createdAt,
            RowVersion = new byte[8]
        };
    }
}