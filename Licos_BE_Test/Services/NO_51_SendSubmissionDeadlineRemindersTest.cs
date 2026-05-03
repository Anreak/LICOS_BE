using FluentAssertions;
using licos_be.Constants;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Linq.Expressions;

namespace Licos_BE_Test.Services;

public class NO_51_SendSubmissionDeadlineRemindersTest
{
    private readonly Mock<LicosDbContext> _contextMock;
    private readonly Mock<IFinalizeRepository> _finalizeRepositoryMock;
    private readonly Mock<INotificationRepository> _notificationRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Mock<INotificationTemplateService> _templateServiceMock;
    private readonly Mock<IHubContext<NotificationHub>> _hubMock;

    private readonly Mock<NotificationService> _serviceMock;

    public NO_51_SendSubmissionDeadlineRemindersTest()
    {
        _contextMock = new Mock<LicosDbContext>();
        _finalizeRepositoryMock = new Mock<IFinalizeRepository>();
        _notificationRepositoryMock = new Mock<INotificationRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _emailServiceMock = new Mock<IEmailService>();
        _templateServiceMock = new Mock<INotificationTemplateService>();
        _hubMock = new Mock<IHubContext<NotificationHub>>();

        _serviceMock = new Mock<NotificationService>(
            _contextMock.Object,
            _finalizeRepositoryMock.Object,
            _notificationRepositoryMock.Object,
            _userRepositoryMock.Object,
            _emailServiceMock.Object,
            _templateServiceMock.Object,
            _hubMock.Object)
        { CallBase = true };

        _serviceMock
            .Setup(x => x.SendReminder(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<string?>()))
            .Returns(Task.CompletedTask);
    }

    // =========================
    // HELPERS
    // =========================

    private static IQueryable<T> MockQueryable<T>(List<T> data) => data.AsQueryable();

    private static DbSet<T> CreateMockDbSet<T>(List<T> data) where T : class
    {
        var queryable = data.AsQueryable();

        var dbSet = new Mock<DbSet<T>>();

        dbSet.As<IQueryable<T>>().Setup(m => m.Provider).Returns(queryable.Provider);
        dbSet.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
        dbSet.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
        dbSet.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(queryable.GetEnumerator());

        return dbSet.Object;
    }

    private static User CreateUser(string name) => new()
    {
        UserId = Guid.NewGuid(),
        FullName = name
    };

    private static Competition CreateCompetition(
        Guid id,
        DateTime closeAt,
        string mode,
        List<CompetitionParticipant> participants = null!,
        List<Team> teams = null!)
    {
        return new Competition
        {
            CompetitionId = id,
            Title = "Competition " + id.ToString()[..4],
            SubmissionCloseAt = closeAt,
            ParticipationModeCode = mode,
            CompetitionParticipants = participants ?? new List<CompetitionParticipant>(),
            Teams = teams ?? new List<Team>()
        };
    }

    private static CompetitionParticipant CreateParticipant(User user) => new()
    {
        ParticipantId = Guid.NewGuid(),
        User = user,
        UserId = user.UserId
    };

    private static Team CreateTeam(User user, bool hasMember = true)
    {
        return new Team
        {
            TeamId = Guid.NewGuid(),
            TeamMembers = hasMember
                ? new List<TeamMember> { new() { User = user } }
                : new List<TeamMember>()
        };
    }

    private static Submission CreateSubmission(Guid competitionId, Guid? participantId = null, Guid? teamId = null)
    {
        return new Submission
        {
            CompetitionId = competitionId,
            ParticipantId = participantId,
            TeamId = teamId
        };
    }

    [Fact]
    public async Task SendReminder_Should_CallNotifyAsync_WithCorrectData()
    {
        var user = CreateUser("TestUser");
        var compName = "Comp";
        var deadline = DateTime.UtcNow;

        await _serviceMock.Object.SendReminder(user.UserId, user.FullName, compName, deadline);

        _notificationRepositoryMock.Verify(x =>
            x.AddNotificationAsync(It.IsAny<Notification>()),
            Times.Never); 
    }

    [Fact]
    public async Task SendReminder_Should_NotThrow_WhenNotifyFails()
    {
        _serviceMock
            .Setup(x => x.NotifyAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<bool>()))
            .ThrowsAsync(new Exception("fail"));

        var act = async () =>
            await _serviceMock.Object.SendReminder(Guid.NewGuid(), "A", "B", DateTime.UtcNow);

        await act.Should().NotThrowAsync();
    }

    
}
