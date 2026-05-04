using FluentAssertions;
using licos_be.Controllers;
using licos_be.DTOs.Admin;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_18_AdminControllerSetStatusTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task SetStatus_InvalidStatus_ReturnsBadRequest()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var dto = new SetStatusDto { Status = "INVALID" };

        // Act
        var result = await controller.SetStatus(Guid.NewGuid(), dto);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { message = "Trạng thái phải là 'REJECTED', 'PROHIBITED', 'ACTIVE', hoặc 'PENDING'." });
    }

    [Fact]
    public async Task SetStatus_UserNotFound_ReturnsNotFound()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var dto = new SetStatusDto { Status = "ACTIVE" };

        // Act
        var result = await controller.SetStatus(Guid.NewGuid(), dto);

        // Assert
        var notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeEquivalentTo(new { message = "Không tìm thấy người dùng." });
    }

    [Fact]
    public async Task SetStatus_AdminSafetyViolation_Returns403()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Users.Add(new User { UserId = userId, Status = "ACTIVE" });
        context.SystemRoles.Add(new SystemRole { RoleId = roleId, RoleCode = "ADMIN" });
        context.UserSystemRoles.Add(new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = userId, RoleId = roleId, IsActive = true });
        await context.SaveChangesAsync();

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var dto = new SetStatusDto { Status = "PROHIBITED" };

        // Act
        var result = await controller.SetStatus(userId, dto);

        // Assert
        var statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(403);
        statusResult.Value.Should().BeEquivalentTo(new { message = "Không thể thay đổi trạng thái. Phải có ít nhất một ADMIN duy trì trạng thái ACTIVE trong hệ thống." });
    }

    [Fact]
    public async Task SetStatus_ValidRequest_ReturnsOkWithMessage()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Users.Add(new User { UserId = userId, Status = "PENDING" });
        await context.SaveChangesAsync();

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var dto = new SetStatusDto { Status = "ACTIVE" };

        // Act
        var result = await controller.SetStatus(userId, dto);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(new { message = "Trạng thái đã được thay đổi thành ACTIVE." });

        var user = await context.Users.FindAsync(userId);
        user.Status.Should().Be("ACTIVE");
    }
}
