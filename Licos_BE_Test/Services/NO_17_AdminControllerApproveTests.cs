using FluentAssertions;
using licos_be.Controllers;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;

namespace Licos_BE_Test.Services;

public class NO_17_AdminControllerApproveTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task Approve_UserNotFound_ReturnsNotFound()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var userId = Guid.NewGuid();

        // Act
        var result = await controller.Approve(userId);

        // Assert
        var notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.Value.Should().BeEquivalentTo(new { message = "Không tìm thấy người dùng." });
    }

    [Fact]
    public async Task Approve_ValidUser_ReturnsOkWithMessage()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Users.Add(new User { UserId = userId, Status = "PENDING" });
        await context.SaveChangesAsync();

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        // Mock User claims
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, adminId.ToString()) };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims)) }
        };

        // Act
        var result = await controller.Approve(userId);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(new { message = "Đã phê duyệt (ACTIVE)." });

        var user = await context.Users.FindAsync(userId);
        user.Status.Should().Be("ACTIVE");

        context.UserAccessAudits.Should().ContainSingle(a => a.UserId == userId && a.Action == "APPROVED");
    }
}
