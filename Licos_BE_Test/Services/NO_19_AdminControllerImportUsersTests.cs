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
using System.Text;

namespace Licos_BE_Test.Services;

public class NO_19_AdminControllerImportUsersTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task ImportUsers_FileNull_ReturnsBadRequest()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var req = new ImportUsersFormDto { File = null, DefaultRole = "MEMBER" };

        // Act
        var result = await controller.ImportUsers(req);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { message = "Tệp trống." });
    }

    [Fact]
    public async Task ImportUsers_InvalidExtension_ReturnsBadRequest()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.txt");
        fileMock.Setup(f => f.Length).Returns(1);

        var req = new ImportUsersFormDto { File = fileMock.Object, DefaultRole = "MEMBER" };

        // Act
        var result = await controller.ImportUsers(req);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.Value.Should().BeEquivalentTo(new { message = "Chỉ hỗ trợ tệp .csv hoặc .xlsx." });
    }

    [Fact]
    public async Task ImportUsers_ValidCsv_CreatesAndUpdatesUsers()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var existingUserId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Users.Add(new User { UserId = existingUserId, Email = "existing@example.com", Status = "PENDING" });
        context.SystemRoles.Add(new SystemRole { RoleId = roleId, RoleCode = "MEMBER" });
        await context.SaveChangesAsync();

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        var csvContent = "Email,Role\nnew@example.com,MEMBER\nexisting@example.com,ORGANIZER\n";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.csv");
        fileMock.Setup(f => f.Length).Returns(stream.Length);
        fileMock.Setup(f => f.OpenReadStream()).Returns(stream);

        var req = new ImportUsersFormDto { File = fileMock.Object, DefaultRole = "MEMBER" };

        // Act
        var result = await controller.ImportUsers(req);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(new { totalRows = 2, created = 1, updated = 1 });

        context.Users.Should().HaveCount(2);
        var newUser = context.Users.Single(u => u.Email == "new@example.com");
        newUser.Status.Should().Be("ACTIVE");

        var existingUser = context.Users.Single(u => u.Email == "existing@example.com");
        existingUser.Status.Should().Be("ACTIVE");
    }
}
