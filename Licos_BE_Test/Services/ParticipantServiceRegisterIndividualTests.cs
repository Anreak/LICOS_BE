using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Moq;

namespace Licos_BE_Test.Services;

public class ParticipantServiceRegisterIndividualTests
{
    private static ParticipantService CreateService(
        Mock<IParticipantRepository> participantRepo,
        Mock<ITeamRepository> teamRepo,
        Mock<IUserRepository> userRepo,
        Mock<IChatService> chatService,
        Mock<INotificationService> notificationService)
    {
        return new ParticipantService(
            participantRepo.Object,
            teamRepo.Object,
            userRepo.Object,
            chatService.Object,
            notificationService.Object);
    }

    private static Competition CreateOpenCompetition(Guid competitionId, string participationMode = ParticipationMode.Any)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            ParticipationModeCode = participationMode,
            RegistrationCloseAt = DateTime.UtcNow.AddHours(1)
        };
    }

    [Fact]
    public async Task RegisterIndividualAsync_CompetitionNotFound_ThrowsKeyNotFoundException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync((Competition?)null);

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*Kh?ng t?m th?y cu?c thi.*");

        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
        participantRepo.Verify(x => x.SaveChangesAsync(), Times.Never);
        chatService.Verify(x => x.AutoJoinCompetitionChatAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_TeamOnlyCompetition_ThrowsInvalidOperationException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo
            .Setup(x => x.GetCompetitionByIdAsync(competitionId))
            .ReturnsAsync(CreateOpenCompetition(competitionId, ParticipationMode.Team));

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*ch? d?nh cho ??i nh?m*");

        userRepo.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>()), Times.Never);
        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_RegistrationClosed_ThrowsInvalidOperationException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo
            .Setup(x => x.GetCompetitionByIdAsync(competitionId))
            .ReturnsAsync(new Competition
            {
                CompetitionId = competitionId,
                ParticipationModeCode = ParticipationMode.Any,
                RegistrationCloseAt = DateTime.UtcNow.AddMinutes(-1)
            });

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*?? k?t th?c*");

        userRepo.Verify(x => x.GetUserByIdAsync(It.IsAny<Guid>()), Times.Never);
        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_UserIsProhibited_ThrowsInvalidOperationException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(CreateOpenCompetition(competitionId));
        userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User
        {
            UserId = userId,
            Status = UserStatus.Prohibited,
            Email = "prohibited@test.com"
        });

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*b? c?m*");

        participantRepo.Verify(x => x.GetParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_ExistingParticipantDisqualified_ThrowsInvalidOperationException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(CreateOpenCompetition(competitionId));
        userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync((User?)null);
        participantRepo
            .Setup(x => x.GetParticipantAsync(competitionId, userId))
            .ReturnsAsync(new CompetitionParticipant
            {
                CompetitionId = competitionId,
                UserId = userId,
                RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified
            });

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*b? lo?i kh?i cu?c thi n?y*");

        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
        participantRepo.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_ExistingParticipantAlreadyRegistered_ThrowsInvalidOperationException()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(CreateOpenCompetition(competitionId));
        userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync((User?)null);
        participantRepo
            .Setup(x => x.GetParticipantAsync(competitionId, userId))
            .ReturnsAsync(new CompetitionParticipant
            {
                CompetitionId = competitionId,
                UserId = userId,
                RegistrationStatusCode = ParticipantRegistrationStatus.Approved
            });

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        Func<Task> act = () => service.RegisterIndividualAsync(competitionId, userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*?? ??ng k? tham gia.*");

        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Never);
        chatService.Verify(x => x.AutoJoinCompetitionChatAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task RegisterIndividualAsync_ValidRequest_AddsParticipant_Saves_AndAutoJoinsChat()
    {
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var participantRepo = new Mock<IParticipantRepository>();
        var teamRepo = new Mock<ITeamRepository>();
        var userRepo = new Mock<IUserRepository>();
        var chatService = new Mock<IChatService>();
        var notificationService = new Mock<INotificationService>();

        CompetitionParticipant? capturedParticipant = null;

        teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(CreateOpenCompetition(competitionId));
        userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User
        {
            UserId = userId,
            Status = UserStatus.Pending,
            Email = "active@test.com"
        });
        participantRepo.Setup(x => x.GetParticipantAsync(competitionId, userId)).ReturnsAsync((CompetitionParticipant?)null);
        participantRepo
            .Setup(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()))
            .Callback<CompetitionParticipant>(p => capturedParticipant = p)
            .Returns(Task.CompletedTask);

        var service = CreateService(participantRepo, teamRepo, userRepo, chatService, notificationService);

        await service.RegisterIndividualAsync(competitionId, userId);

        capturedParticipant.Should().NotBeNull();
        capturedParticipant!.CompetitionId.Should().Be(competitionId);
        capturedParticipant.UserId.Should().Be(userId);
        capturedParticipant.RegistrationStatusCode.Should().Be(ParticipantRegistrationStatus.Approved);
        capturedParticipant.RegisteredAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        participantRepo.Verify(x => x.AddParticipantAsync(It.IsAny<CompetitionParticipant>()), Times.Once);
        participantRepo.Verify(x => x.SaveChangesAsync(), Times.Once);
        chatService.Verify(x => x.AutoJoinCompetitionChatAsync(competitionId, userId), Times.Once);
    }
}
