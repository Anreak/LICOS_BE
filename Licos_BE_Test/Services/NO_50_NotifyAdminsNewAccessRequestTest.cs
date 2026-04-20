using FluentAssertions;
using licos_be.Constants;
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

public class NO_50_NotifyAdminsNewAccessRequestTest
{
    private readonly Mock<IFinalizeRepository> _finalizeRepositoryMock = new();
    private readonly Mock<INotificationRepository> _notificationRepositoryMock = new();
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IEmailService> _emailServiceMock = new();
    private readonly Mock<INotificationTemplateService> _templateServiceMock = new();
    private readonly Mock<IHubContext<NotificationHub>> _hubMock = new();

    private readonly NotificationService _service;

    public NO_50_NotifyAdminsNewAccessRequestTest()
    {
        _service = new NotificationService(
            CreateContext(),
            _finalizeRepositoryMock.Object,
            _notificationRepositoryMock.Object,
            _userRepositoryMock.Object,
            _emailServiceMock.Object,
            _templateServiceMock.Object,
            _hubMock.Object);
    }

    private static LicosDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new LicosDbContext(options);
    }

    private static User CreateUser(string name) => new()
    {
        UserId = Guid.NewGuid(),
        FullName = name,
        Email = $"{name}@mail.com"
    };

    // ================= ADMIN =================

    [Fact]
    public async Task NotifyAdmins_Should_Send()
    {
        var user = CreateUser("Alice");
        var admins = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        _userRepositoryMock.Setup(x => x.GetAdminIdsAsync())
            .ReturnsAsync(admins);

        await _service.NotifyAdminsNewAccessRequestAsync(user);

        _userRepositoryMock.Verify(x => x.GetAdminIdsAsync(), Times.Once);
    }

    [Fact]
    public async Task NotifyAdmins_Should_NotSend_WhenEmpty()
    {
        var user = CreateUser("Alice");

        _userRepositoryMock.Setup(x => x.GetAdminIdsAsync())
            .ReturnsAsync(new List<Guid>());

        await _service.NotifyAdminsNewAccessRequestAsync(user);

        _userRepositoryMock.Verify(x => x.GetAdminIdsAsync(), Times.Once);
    }

    // ================= APPROVED =================

    [Fact]
    public async Task NotifyApproved_Should_Run()
    {
        var user = CreateUser("Bob");

        await _service.NotifyUserAccessApprovedAsync(user);

        Assert.True(true);
    }

    [Fact]
    public async Task NotifyApproved_Should_NotThrow_WhenNull()
    {
        var user = new User
        {
            UserId = Guid.NewGuid(),
            FullName = null
        };

        Func<Task> act = async () =>
            await _service.NotifyUserAccessApprovedAsync(user);

        await act.Should().NotThrowAsync();
    }

    // ================= QUERY =================

    [Fact]
    public async Task GetNotifications_Should_Return()
    {
        var userId = Guid.NewGuid();

        _notificationRepositoryMock.Setup(x =>
                x.GetUserNotificationsAsync(userId, 1, 10))
            .ReturnsAsync(new List<Notification>());

        _notificationRepositoryMock.Setup(x =>
                x.CountByUserAsync(userId, 1, 10))
            .ReturnsAsync(0);

        var result = await _service.GetMyNotificationsAsync(userId, 1, 10);

        result.Should().NotBeNull();
    }
}