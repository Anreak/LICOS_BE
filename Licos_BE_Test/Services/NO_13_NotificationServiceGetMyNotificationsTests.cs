using FluentAssertions;
using licos_be.DTOs.Notification;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_13_NotificationServiceGetMyNotificationsTests
{
    private readonly Mock<LicosDbContext> _contextMock;
    private readonly Mock<IFinalizeRepository> _finalizeRepositoryMock;
    private readonly Mock<INotificationRepository> _notificationRepositoryMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Mock<INotificationTemplateService> _templateServiceMock;
    private readonly Mock<IHubContext<NotificationHub>> _hubContextMock;
    private readonly NotificationService _service;

    public NO_13_NotificationServiceGetMyNotificationsTests()
    {
        _contextMock = new Mock<LicosDbContext>();
        _finalizeRepositoryMock = new Mock<IFinalizeRepository>();
        _notificationRepositoryMock = new Mock<INotificationRepository>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _emailServiceMock = new Mock<IEmailService>();
        _templateServiceMock = new Mock<INotificationTemplateService>();
        _hubContextMock = new Mock<IHubContext<NotificationHub>>();

        _service = new NotificationService(
            _contextMock.Object,
            _finalizeRepositoryMock.Object,
            _notificationRepositoryMock.Object,
            _userRepositoryMock.Object,
            _emailServiceMock.Object,
            _templateServiceMock.Object,
            _hubContextMock.Object);
    }

    [Fact]
    public async Task GetMyNotificationsAsync_WhenUserHasNotifications_ShouldReturnNotifications()
    {
        // Arrange
        var userId = Guid.NewGuid();
        const int page = 1;
        const int pageSize = 10;
        var createdAt = DateTime.UtcNow;

        var notifications = new List<Notification>
        {
            new()
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = userId,
                Title = "Title 1",
                Message = "Message 1",
                Type = "INFO",
                CreatedAt = createdAt,
                IsRead = false
            },
            new()
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = userId,
                Title = "Title 2",
                Message = "Message 2",
                Type = "ALERT",
                CreatedAt = createdAt.AddMinutes(-5),
                IsRead = true
            }
        };

        _notificationRepositoryMock
            .Setup(x => x.GetUserNotificationsAsync(userId, page, pageSize))
            .ReturnsAsync(notifications);
        _notificationRepositoryMock
            .Setup(x => x.CountByUserAsync(userId, page, pageSize))
            .ReturnsAsync(notifications.Count);

        // Act
        var result = await _service.GetMyNotificationsAsync(userId, page, pageSize);

        // Assert
        result.Should().NotBeNull();
        result.Notifications.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Notifications.Should().BeEquivalentTo(
            new List<NotificationResponseDTO>
            {
                new()
                {
                    NotificationId = notifications[0].NotificationId,
                    Content = notifications[0].Message,
                    Type = notifications[0].Type,
                    CreatedAt = notifications[0].CreatedAt,
                    IsRead = notifications[0].IsRead
                },
                new()
                {
                    NotificationId = notifications[1].NotificationId,
                    Content = notifications[1].Message,
                    Type = notifications[1].Type,
                    CreatedAt = notifications[1].CreatedAt,
                    IsRead = notifications[1].IsRead
                }
            });

        _notificationRepositoryMock.Verify(x => x.GetUserNotificationsAsync(userId, page, pageSize), Times.Once);
        _notificationRepositoryMock.Verify(x => x.CountByUserAsync(userId, page, pageSize), Times.Once);
    }

    [Fact]
    public async Task GetMyNotificationsAsync_WhenNoNotifications_ShouldReturnEmptyList()
    {
        // Arrange
        var userId = Guid.NewGuid();
        const int page = 1;
        const int pageSize = 10;

        _notificationRepositoryMock
            .Setup(x => x.GetUserNotificationsAsync(userId, page, pageSize))
            .ReturnsAsync(new List<Notification>());

        // Act
        var result = await _service.GetMyNotificationsAsync(userId, page, pageSize);

        // Assert
        result.Should().NotBeNull();
        result.Notifications.Should().BeEmpty();
        result.TotalCount.Should().Be(0);

        _notificationRepositoryMock.Verify(x => x.GetUserNotificationsAsync(userId, page, pageSize), Times.Once);
        _notificationRepositoryMock.Verify(x => x.CountByUserAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetMyNotificationsAsync_ShouldFilterByUserIdCorrectly()
    {
        // Arrange
        var expectedUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        const int page = 2;
        const int pageSize = 5;

        var notifications = new List<Notification>
        {
            new()
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = expectedUserId,
                Title = "User notification",
                Message = "Only requested user's notifications should be returned",
                Type = "INFO",
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            }
        };

        _notificationRepositoryMock
            .Setup(x => x.GetUserNotificationsAsync(expectedUserId, page, pageSize))
            .ReturnsAsync(notifications);
        _notificationRepositoryMock
            .Setup(x => x.CountByUserAsync(expectedUserId, page, pageSize))
            .ReturnsAsync(1);

        // Act
        var result = await _service.GetMyNotificationsAsync(expectedUserId, page, pageSize);

        // Assert
        result.Notifications.Should().ContainSingle();
        result.Notifications[0].NotificationId.Should().Be(notifications[0].NotificationId);

        _notificationRepositoryMock.Verify(
            x => x.GetUserNotificationsAsync(
                It.Is<Guid>(id => id == expectedUserId && id != otherUserId),
                It.Is<int>(p => p == page),
                It.Is<int>(ps => ps == pageSize)),
            Times.Once);
        _notificationRepositoryMock.Verify(
            x => x.CountByUserAsync(
                It.Is<Guid>(id => id == expectedUserId && id != otherUserId),
                It.Is<int>(p => p == page),
                It.Is<int>(ps => ps == pageSize)),
            Times.Once);
    }

    [Fact]
    public async Task GetMyNotificationsAsync_WhenPaginationIsProvided_ShouldHandlePaginationCorrectly()
    {
        // Arrange
        var userId = Guid.NewGuid();
        const int page = 3;
        const int pageSize = 2;
        const int totalCount = 7;

        var pagedNotifications = new List<Notification>
        {
            new()
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = userId,
                Title = "Page item 1",
                Message = "Notification on requested page",
                Type = "INFO",
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            },
            new()
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = userId,
                Title = "Page item 2",
                Message = "Second notification on requested page",
                Type = "INFO",
                CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                IsRead = true
            }
        };

        _notificationRepositoryMock
            .Setup(x => x.GetUserNotificationsAsync(userId, page, pageSize))
            .ReturnsAsync(pagedNotifications);
        _notificationRepositoryMock
            .Setup(x => x.CountByUserAsync(userId, page, pageSize))
            .ReturnsAsync(totalCount);

        // Act
        var result = await _service.GetMyNotificationsAsync(userId, page, pageSize);

        // Assert
        result.Notifications.Should().HaveCount(pageSize);
        result.TotalCount.Should().Be(totalCount);

        _notificationRepositoryMock.Verify(x => x.GetUserNotificationsAsync(userId, page, pageSize), Times.Once);
        _notificationRepositoryMock.Verify(x => x.CountByUserAsync(userId, page, pageSize), Times.Once);
    }

    [Fact]
    public async Task GetMyNotificationsAsync_WhenRepositoryFails_ShouldThrowException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        const int page = 1;
        const int pageSize = 10;

        _notificationRepositoryMock
            .Setup(x => x.GetUserNotificationsAsync(userId, page, pageSize))
            .ThrowsAsync(new InvalidOperationException("Repository failure"));

        // Act
        Func<Task> act = async () => await _service.GetMyNotificationsAsync(userId, page, pageSize);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().NotBeNullOrWhiteSpace();

        _notificationRepositoryMock.Verify(x => x.GetUserNotificationsAsync(userId, page, pageSize), Times.Once);
        _notificationRepositoryMock.Verify(x => x.CountByUserAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task SendCompetitionRemindersAsync_Should_SendNotificationsToUsersWithinReminderWindow()
    {
        await using var context = CreateReminderContext();
        var reminderWindow = TimeSpan.FromHours(2);
        var competitionId = Guid.NewGuid();
        var participantOne = CreateUser("Alice");
        var participantTwo = CreateUser("Bob");

        context.Competitions.Add(CreateCompetition(
            competitionId,
            DateTime.UtcNow.AddMinutes(30),
            CreateParticipant(competitionId, participantOne),
            CreateParticipant(competitionId, participantTwo)));
        await context.SaveChangesAsync();

        var serviceMock = CreateReminderServiceMock(context);

        await serviceMock.Object.SendCompetitionRemindersAsync(reminderWindow);

        serviceMock.Verify(x => x.NotifyBulkAsync(
                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
                    payloads.Count == 2 &&
                    payloads.Select(p => p.userId).OrderBy(id => id).SequenceEqual(
                        new[] { participantOne.UserId, participantTwo.UserId }.OrderBy(id => id))),
                It.IsAny<string>(),
                true),
            Times.Once);
    }

    [Fact]
    public async Task SendCompetitionRemindersAsync_Should_NotSendNotificationsWhenCompetitionIsOutsideReminderWindow()
    {
        await using var context = CreateReminderContext();
        var reminderWindow = TimeSpan.FromHours(1);
        var competitionId = Guid.NewGuid();
        var participant = CreateUser("Alice");

        context.Competitions.Add(CreateCompetition(
            competitionId,
            DateTime.UtcNow.AddHours(3),
            CreateParticipant(competitionId, participant)));
        await context.SaveChangesAsync();

        var serviceMock = CreateReminderServiceMock(context);

        await serviceMock.Object.SendCompetitionRemindersAsync(reminderWindow);

        serviceMock.Verify(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Fact]
    public async Task SendCompetitionRemindersAsync_Should_NotSendNotificationsWhenParticipantsListIsEmpty()
    {
        await using var context = CreateReminderContext();

        context.Competitions.Add(CreateCompetition(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(20)));
        await context.SaveChangesAsync();

        var serviceMock = CreateReminderServiceMock(context);

        await serviceMock.Object.SendCompetitionRemindersAsync(TimeSpan.FromHours(1));

        serviceMock.Verify(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Fact]
    public async Task SendCompetitionRemindersAsync_Should_NotSendNotificationsToUsersWhoAlreadyReceivedThem()
    {
        await using var context = CreateReminderContext();
        var competitionId = Guid.NewGuid();
        var type = $"CR:{competitionId.ToString()[..8]}";
        var sentUser = CreateUser("Alice");
        var unsentUser = CreateUser("Bob");

        context.Competitions.Add(CreateCompetition(
            competitionId,
            DateTime.UtcNow.AddMinutes(25),
            CreateParticipant(competitionId, sentUser),
            CreateParticipant(competitionId, unsentUser)));
        context.Notifications.Add(new Notification
        {
            NotificationId = Guid.NewGuid(),
            ReceiverId = sentUser.UserId,
            Title = "Existing reminder",
            Message = "Already sent",
            Type = type,
            IsRead = false,
            CreatedAt = DateTime.UtcNow,
            Receiver = sentUser
        });
        await context.SaveChangesAsync();

        var serviceMock = CreateReminderServiceMock(context);

        await serviceMock.Object.SendCompetitionRemindersAsync(TimeSpan.FromHours(1));

        serviceMock.Verify(x => x.NotifyBulkAsync(
                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
                    payloads.Count == 1 && payloads[0].userId == unsentUser.UserId),
                type,
                true),
            Times.Once);
    }

    [Fact]
    public async Task SendCompetitionRemindersAsync_Should_GenerateCorrectNotificationTypePerCompetition()
    {
        await using var context = CreateReminderContext();
        var competitionId = Guid.Parse("12345678-1234-1234-1234-1234567890ab");
        var expectedType = "CR:12345678";
        var participant = CreateUser("Alice");
        string? capturedType = null;
        List<(Guid userId, Dictionary<string, string> data)>? capturedPayloads = null;

        context.Competitions.Add(CreateCompetition(
            competitionId,
            DateTime.UtcNow.AddMinutes(10),
            CreateParticipant(competitionId, participant)));
        await context.SaveChangesAsync();

        var serviceMock = CreateReminderServiceMock(context);
        serviceMock
            .Setup(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Callback<List<(Guid userId, Dictionary<string, string> data)>, string, bool>((payloads, type, _) =>
            {
                capturedPayloads = payloads;
                capturedType = type;
            })
            .Returns(Task.CompletedTask);

        await serviceMock.Object.SendCompetitionRemindersAsync(TimeSpan.FromHours(1));

        capturedType.Should().Be(expectedType);
        capturedPayloads.Should().NotBeNull();
        capturedPayloads.Should().ContainSingle();
        capturedPayloads![0].data["CompetitionId"].Should().Be(competitionId.ToString());
    }

    private static Mock<NotificationService> CreateReminderServiceMock(LicosDbContext context)
    {
        var serviceMock = new Mock<NotificationService>(
            context,
            new Mock<IFinalizeRepository>().Object,
            new Mock<INotificationRepository>().Object,
            new Mock<IUserRepository>().Object,
            new Mock<IEmailService>().Object,
            new Mock<INotificationTemplateService>().Object,
            new Mock<IHubContext<NotificationHub>>().Object)
        {
            CallBase = true
        };

        serviceMock
            .Setup(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        return serviceMock;
    }

    private static LicosDbContext CreateReminderContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new LicosDbContext(options);
    }

    private static Competition CreateCompetition(
        Guid competitionId,
        DateTime registrationOpenAt,
        params CompetitionParticipant[] participants)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = $"COMP-{competitionId.ToString("N")[..8]}",
            Title = "Reminder Test Competition",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = "OPEN",
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "ORG",
            OrganizerWeightPct = 50,
            LikeWeightPct = 50,
            TotalBudgetVnd = 1000,
            RegistrationOpenAt = registrationOpenAt,
            RegistrationCloseAt = registrationOpenAt.AddDays(1),
            SubmissionOpenAt = registrationOpenAt.AddDays(2),
            SubmissionCloseAt = registrationOpenAt.AddDays(3),
            ExpectedResultsPublishedAt = registrationOpenAt.AddDays(4),
            MentorReviewStatusCode = "PENDING",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            CompetitionParticipants = participants.ToList()
        };
    }

    private static CompetitionParticipant CreateParticipant(Guid competitionId, User user)
    {
        return new CompetitionParticipant
        {
            ParticipantId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = user.UserId,
            User = user,
            RegistrationStatusCode = "REGISTERED",
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static User CreateUser(string fullName)
    {
        return new User
        {
            UserId = Guid.NewGuid(),
            FullName = fullName,
            Email = $"{fullName.ToLowerInvariant()}@example.com",
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }
}
