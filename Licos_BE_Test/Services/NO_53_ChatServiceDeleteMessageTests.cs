using FluentAssertions;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_53_ChatServiceDeleteMessageTests
{
    private readonly Mock<IChatRepository> _chatRepositoryMock;
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
    private readonly Mock<IHubContext<ChatHub>> _hubContextMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<LicosDbContext> _contextMock;
    private readonly ChatService _service;

    public NO_53_ChatServiceDeleteMessageTests()
    {
        _chatRepositoryMock = new Mock<IChatRepository>();
        _competitionRepositoryMock = new Mock<ICompetitionRepository>();
        _hubContextMock = new Mock<IHubContext<ChatHub>>();
        _notificationServiceMock = new Mock<INotificationService>();
        _contextMock = new Mock<LicosDbContext>();

        _service = new ChatService(
            _chatRepositoryMock.Object,
            _competitionRepositoryMock.Object,
            _hubContextMock.Object,
            _notificationServiceMock.Object,
            _contextMock.Object);
    }

    [Fact]
    public async Task DeleteMessageAsync_MessageNotFound_ThrowsException()
    {
        // Arrange
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _chatRepositoryMock
            .Setup(x => x.GetMessageByIdAsync(messageId))
            .ReturnsAsync((Message?)null);

        // Act
        Func<Task> act = async () => await _service.DeleteMessageAsync(messageId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Tin nhắn không tồn tại");

        _chatRepositoryMock.Verify(x => x.GetMessageByIdAsync(messageId), Times.Once);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        _hubContextMock.Verify(x => x.Clients, Times.Never);
    }

    [Fact]
    public async Task DeleteMessageAsync_UserIsNotSender_ThrowsException()
    {
        // Arrange
        var messageId = Guid.NewGuid();
        var senderUserId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var message = new Message
        {
            MessageId = messageId,
            ConversationId = Guid.NewGuid(),
            SenderUserId = senderUserId
        };

        _chatRepositoryMock
            .Setup(x => x.GetMessageByIdAsync(messageId))
            .ReturnsAsync(message);

        // Act
        Func<Task> act = async () => await _service.DeleteMessageAsync(messageId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Bạn không có quyền xoá");

        _chatRepositoryMock.Verify(x => x.GetMessageByIdAsync(messageId), Times.Once);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        _hubContextMock.Verify(x => x.Clients, Times.Never);
    }

    [Fact]
    public async Task DeleteMessageAsync_MessageAlreadyDeleted_ReturnsWithoutSavingOrSendingEvent()
    {
        // Arrange
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var message = new Message
        {
            MessageId = messageId,
            ConversationId = Guid.NewGuid(),
            SenderUserId = userId,
            DeletedAt = DateTime.UtcNow
        };

        _chatRepositoryMock
            .Setup(x => x.GetMessageByIdAsync(messageId))
            .ReturnsAsync(message);

        // Act
        await _service.DeleteMessageAsync(messageId, userId);

        // Assert
        message.DeletedAt.Should().NotBeNull();
        _chatRepositoryMock.Verify(x => x.GetMessageByIdAsync(messageId), Times.Once);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        _hubContextMock.Verify(x => x.Clients, Times.Never);
    }

    [Fact]
    public async Task DeleteMessageAsync_ValidSender_DeletesMessageSavesAndSendsRealtimeEvent()
    {
        // Arrange
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var conversationId = Guid.NewGuid();
        var message = new Message
        {
            MessageId = messageId,
            ConversationId = conversationId,
            SenderUserId = userId
        };
        var clientsMock = new Mock<IHubClients>();
        var groupProxyMock = new Mock<IClientProxy>();
        object?[]? sentArguments = null;
        string? sentMethod = null;

        clientsMock
            .Setup(x => x.Group(conversationId.ToString()))
            .Returns(groupProxyMock.Object);
        _hubContextMock
            .SetupGet(x => x.Clients)
            .Returns(clientsMock.Object);
        groupProxyMock
            .Setup(x => x.SendCoreAsync(
                It.IsAny<string>(),
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>((method, args, _) =>
            {
                sentMethod = method;
                sentArguments = args;
            })
            .Returns(Task.CompletedTask);
        _chatRepositoryMock
            .Setup(x => x.GetMessageByIdAsync(messageId))
            .ReturnsAsync(message);
        _chatRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var beforeDelete = DateTime.UtcNow;

        // Act
        await _service.DeleteMessageAsync(messageId, userId);

        var afterDelete = DateTime.UtcNow;

        // Assert
        message.DeletedAt.Should().NotBeNull();
        message.DeletedAt.Should().BeOnOrAfter(beforeDelete);
        message.DeletedAt.Should().BeOnOrBefore(afterDelete);
        sentMethod.Should().Be("MessageDeleted");
        sentArguments.Should().NotBeNull();
        sentArguments.Should().HaveCount(1);

        var payload = sentArguments![0];
        payload.Should().NotBeNull();
        payload!.GetType().GetProperty("messageId")!.GetValue(payload).Should().Be(messageId);
        payload.GetType().GetProperty("conversationId")!.GetValue(payload).Should().Be(conversationId);

        _chatRepositoryMock.Verify(x => x.GetMessageByIdAsync(messageId), Times.Once);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        _hubContextMock.Verify(x => x.Clients, Times.Once);
        clientsMock.Verify(x => x.Group(conversationId.ToString()), Times.Once);
        groupProxyMock.Verify(x => x.SendCoreAsync(
            "MessageDeleted",
            It.Is<object?[]>(args =>
                args.Length == 1 &&
                args[0] != null &&
                args[0]!.GetType().GetProperty("messageId")!.GetValue(args[0])!.Equals(messageId) &&
                args[0]!.GetType().GetProperty("conversationId")!.GetValue(args[0])!.Equals(conversationId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
