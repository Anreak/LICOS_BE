using System.Collections;
using System.Linq.Expressions;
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
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_16_AdminControllerGetDashboardStatsTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task GetDashboardStatsAsync_ReturnsOkWithAggregatedStats()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var generatedAt = DateTime.UtcNow;

        await using var context = new LicosDbContext(options);
        context.Users.AddRange(
            new User { UserId = Guid.NewGuid(), Status = "ACTIVE", CreatedAt = generatedAt.AddDays(-1) },
            new User { UserId = Guid.NewGuid(), Status = "PENDING", CreatedAt = generatedAt.AddDays(-2) },
            new User { UserId = Guid.NewGuid(), Status = "PROHIBITED", CreatedAt = generatedAt.AddDays(-3) });
        context.Competitions.AddRange(
            new Competition { CompetitionId = Guid.NewGuid(), StatusCode = "OPEN", CreatedAt = generatedAt.AddDays(-1), MentorReviewStatusCode = "PENDING" },
            new Competition { CompetitionId = Guid.NewGuid(), StatusCode = "CLOSED", CreatedAt = generatedAt.AddDays(-2) });
        context.Submissions.Add(new Submission { SubmissionId = Guid.NewGuid(), CompetitionId = Guid.NewGuid() });
        context.AppealCases.Add(new AppealCase { AppealCaseId = Guid.NewGuid(), StatusCode = "OPEN" });
        await context.SaveChangesAsync();

        var notificationServiceMock = new Mock<INotificationService>();
        var controller = new AdminController(
            new AdminService(context, notificationServiceMock.Object),
            new Mock<IAdminCompetitionStatusDemoService>().Object,
            new Mock<ILogger<AdminController>>().Object);

        // Act
        var result = await controller.GetDashboardStatsAsync(CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<AdminDashboardStatsResponseDto>().Subject;

        response.Summary.TotalUsers.Should().Be(3);
        response.Summary.ActiveUsers.Should().Be(1);
        response.Summary.PendingUsers.Should().Be(1);
        response.Summary.ProhibitedUsers.Should().Be(1);
        response.Summary.TotalCompetitions.Should().Be(2);
        response.Summary.TotalSubmissions.Should().Be(1);
        response.Summary.OpenAppeals.Should().Be(1);
        response.Summary.PendingMentorReviews.Should().Be(1);

        response.UserStatusBreakdown.Should().HaveCount(3);
        response.CompetitionStatusBreakdown.Should().HaveCount(2);
        response.WeeklyTrend.Should().NotBeNull();
        response.TopCompetitions.Should().HaveCount(2);
    }
}
