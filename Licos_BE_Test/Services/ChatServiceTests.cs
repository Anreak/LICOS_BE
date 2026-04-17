using FluentAssertions;
using licos_be.Constants;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace Licos_BE_Test.Services;

public class ChatServiceTests
{
    private readonly Mock<IChatRepository> _chatRepositoryMock;
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
    private readonly Mock<IHubContext<ChatHub>> _hubContextMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<LicosDbContext> _contextMock;
    private readonly ChatService _service;

    public ChatServiceTests()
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
    public async Task GetOrCreatePrivateChatAsync_ShouldThrowException_WhenCompetitionNotFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync((Competition?)null);

        // Act
        Func<Task> act = async () => await _service.GetOrCreatePrivateChatAsync(competitionId, memberId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không tìm thấy cuộc thi");

        _competitionRepositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
        _competitionRepositoryMock.Verify(x => x.IsUserRegisteredAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.GetPrivateChatAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.AddConversationAsync(It.IsAny<Conversation>()), Times.Never);
    }

    [Fact]
    public async Task GetOrCreatePrivateChatAsync_ShouldThrowException_WhenUserIsNotRegisteredInCompetition()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var competition = new Competition
        {
            CompetitionId = competitionId,
            CreatedByUserId = organizerId
        };

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.IsUserRegisteredAsync(competitionId, memberId))
            .ReturnsAsync(false);

        // Act
        Func<Task> act = async () => await _service.GetOrCreatePrivateChatAsync(competitionId, memberId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Bạn không được phép trò chuyện trong cuộc thi này.");

        _competitionRepositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
        _competitionRepositoryMock.Verify(x => x.IsUserRegisteredAsync(competitionId, memberId), Times.Once);
        _chatRepositoryMock.Verify(x => x.GetPrivateChatAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.AddConversationAsync(It.IsAny<Conversation>()), Times.Never);
    }

    [Fact]
    public async Task GetOrCreatePrivateChatAsync_ShouldReturnExistingConversationId_WhenExistingPrivateChatFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var existingConversationId = Guid.NewGuid();
        var competition = new Competition
        {
            CompetitionId = competitionId,
            CreatedByUserId = organizerId
        };
        var existingConversation = new Conversation
        {
            ConversationId = existingConversationId,
            CompetitionId = competitionId,
            ConversationTypeCode = ConversationTypeCode.PRIVATE,
            CreatedByUserId = memberId,
            Title = "Existing private chat"
        };

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.IsUserRegisteredAsync(competitionId, memberId))
            .ReturnsAsync(true);
        _chatRepositoryMock
            .Setup(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId))
            .ReturnsAsync(existingConversation);

        // Act
        var result = await _service.GetOrCreatePrivateChatAsync(competitionId, memberId);

        // Assert
        result.Should().Be(existingConversationId);

        _competitionRepositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
        _competitionRepositoryMock.Verify(x => x.IsUserRegisteredAsync(competitionId, memberId), Times.Once);
        _chatRepositoryMock.Verify(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId), Times.Once);
        _chatRepositoryMock.Verify(x => x.AddConversationAsync(It.IsAny<Conversation>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.AddConversationParticipantAsync(It.IsAny<ConversationParticipant>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task GetOrCreatePrivateChatAsync_ShouldCreateNewPrivateChat_WhenNoExistingChatFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var competition = new Competition
        {
            CompetitionId = competitionId,
            CreatedByUserId = organizerId
        };
        Conversation? createdConversation = null;
        var addedParticipants = new List<ConversationParticipant>();

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.IsUserRegisteredAsync(competitionId, memberId))
            .ReturnsAsync(true);
        _chatRepositoryMock
            .Setup(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId))
            .ReturnsAsync((Conversation?)null);
        _chatRepositoryMock
            .Setup(x => x.AddConversationAsync(It.IsAny<Conversation>()))
            .Callback<Conversation>(conversation => createdConversation = conversation)
            .Returns(Task.CompletedTask);
        _chatRepositoryMock
            .Setup(x => x.AddConversationParticipantAsync(It.IsAny<ConversationParticipant>()))
            .Callback<ConversationParticipant>(participant => addedParticipants.Add(participant))
            .Returns(Task.CompletedTask);
        _chatRepositoryMock
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.GetOrCreatePrivateChatAsync(competitionId, memberId);

        // Assert
        result.Should().NotBeEmpty();
        createdConversation.Should().NotBeNull();
        createdConversation!.ConversationId.Should().Be(result);
        createdConversation.CompetitionId.Should().Be(competitionId);
        createdConversation.CreatedByUserId.Should().Be(memberId);
        createdConversation.ConversationTypeCode.Should().Be(ConversationTypeCode.PRIVATE);
        createdConversation.Title.Should().Be("Trò chuyện với ban tổ chức");

        addedParticipants.Should().HaveCount(2);
        addedParticipants.Should().ContainSingle(x =>
            x.ConversationId == result &&
            x.UserId == memberId &&
            x.ParticipantRoleCode == "MEMBER" &&
            x.IsActive);
        addedParticipants.Should().ContainSingle(x =>
            x.ConversationId == result &&
            x.UserId == organizerId &&
            x.ParticipantRoleCode == "ORGANIZER" &&
            x.IsActive);

        _competitionRepositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
        _competitionRepositoryMock.Verify(x => x.IsUserRegisteredAsync(competitionId, memberId), Times.Once);
        _chatRepositoryMock.Verify(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId), Times.Once);
        _chatRepositoryMock.Verify(
            x => x.AddConversationAsync(It.Is<Conversation>(conversation =>
                conversation.CompetitionId == competitionId &&
                conversation.CreatedByUserId == memberId &&
                conversation.ConversationTypeCode == ConversationTypeCode.PRIVATE &&
                conversation.Title == "Trò chuyện với ban tổ chức")),
            Times.Once);
        _chatRepositoryMock.Verify(
            x => x.AddConversationParticipantAsync(It.Is<ConversationParticipant>(participant =>
                participant.ConversationId == result &&
                participant.UserId == memberId &&
                participant.ParticipantRoleCode == "MEMBER" &&
                participant.IsActive)),
            Times.Once);
        _chatRepositoryMock.Verify(
            x => x.AddConversationParticipantAsync(It.Is<ConversationParticipant>(participant =>
                participant.ConversationId == result &&
                participant.UserId == organizerId &&
                participant.ParticipantRoleCode == "ORGANIZER" &&
                participant.IsActive)),
            Times.Once);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetOrCreatePrivateChatAsync_ShouldPropagateException_WhenRepositoryThrowsException()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var expectedException = new InvalidOperationException("Repository failure");
        var competition = new Competition
        {
            CompetitionId = competitionId,
            CreatedByUserId = organizerId
        };

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.IsUserRegisteredAsync(competitionId, memberId))
            .ReturnsAsync(true);
        _chatRepositoryMock
            .Setup(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId))
            .ThrowsAsync(expectedException);

        // Act
        Func<Task> act = async () => await _service.GetOrCreatePrivateChatAsync(competitionId, memberId);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Should().BeSameAs(expectedException);

        _competitionRepositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
        _competitionRepositoryMock.Verify(x => x.IsUserRegisteredAsync(competitionId, memberId), Times.Once);
        _chatRepositoryMock.Verify(x => x.GetPrivateChatAsync(competitionId, memberId, organizerId), Times.Once);
        _chatRepositoryMock.Verify(x => x.AddConversationAsync(It.IsAny<Conversation>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.AddConversationParticipantAsync(It.IsAny<ConversationParticipant>()), Times.Never);
        _chatRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }
}
