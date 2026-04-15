using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_3_ParticipantServiceTests
{
    private readonly Mock<IParticipantRepository> _participantRepo;
    private readonly Mock<ITeamRepository> _teamRepo;
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IChatService> _chatService;
    private readonly Mock<INotificationService> _notificationService;
    private readonly ParticipantService _service;

    public NO_3_ParticipantServiceTests()
    {
        _participantRepo = new Mock<IParticipantRepository>();
        _teamRepo = new Mock<ITeamRepository>();
        _userRepo = new Mock<IUserRepository>();
        _chatService = new Mock<IChatService>();
        _notificationService = new Mock<INotificationService>();

        _service = new ParticipantService(
            _participantRepo.Object,
            _teamRepo.Object,
            _userRepo.Object,
            _chatService.Object,
            _notificationService.Object);
    }

    private static Competition CreateOpenCompetition(Guid id, string mode = ParticipationMode.Any)
    {
        return new Competition
        {
            CompetitionId = id,
            ParticipationModeCode = mode,
            RegistrationCloseAt = DateTime.UtcNow.AddDays(1)
        };
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_Success()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId);
        
        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);
        _userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User { UserId = userId, Status = "ACTIVE" });
        _participantRepo.Setup(x => x.GetParticipantAsync(competitionId, userId)).ReturnsAsync((CompetitionParticipant?)null);

        // Act
        await _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        _participantRepo.Verify(x => x.AddParticipantAsync(It.Is<CompetitionParticipant>(p => 
            p.CompetitionId == competitionId && 
            p.UserId == userId && 
            p.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)), Times.Once);
        _participantRepo.Verify(x => x.SaveChangesAsync(), Times.Once);
        _chatService.Verify(x => x.AutoJoinCompetitionChatAsync(competitionId, userId), Times.Once);
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_CompetitionNotFound()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync((Competition?)null);

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Không tìm thấy cuộc thi.");
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_TeamOnlyMode()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId, ParticipationMode.Team);
        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Cuộc thi này chỉ dành cho đội nhóm.");
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_RegistrationClosed()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId);
        competition.RegistrationCloseAt = DateTime.UtcNow.AddMinutes(-5);
        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Thời gian đăng ký đã kết thúc.");
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_UserProhibited()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId);
        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);
        _userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User { UserId = userId, Status = UserStatus.Prohibited });

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Bạn đã bị cấm tham gia vào bất kỳ cuộc thi nào.");
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_AlreadyDisqualified()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId);
        var existing = new CompetitionParticipant 
        { 
            CompetitionId = competitionId, 
            UserId = userId, 
            RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified 
        };

        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);
        _userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User { UserId = userId, Status = "ACTIVE" });
        _participantRepo.Setup(x => x.GetParticipantAsync(competitionId, userId)).ReturnsAsync(existing);

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Bạn đã bị loại khỏi cuộc thi này.");
    }

    [Fact]
    public async Task NO_3_RegisterIndividualAsync_AlreadyRegistered()
    {
        // Assemble
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateOpenCompetition(competitionId);
        var existing = new CompetitionParticipant 
        { 
            CompetitionId = competitionId, 
            UserId = userId, 
            RegistrationStatusCode = ParticipantRegistrationStatus.Approved 
        };

        _teamRepo.Setup(x => x.GetCompetitionByIdAsync(competitionId)).ReturnsAsync(competition);
        _userRepo.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(new User { UserId = userId, Status = "ACTIVE" });
        _participantRepo.Setup(x => x.GetParticipantAsync(competitionId, userId)).ReturnsAsync(existing);

        // Act
        Func<Task> act = () => _service.RegisterIndividualAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Đã đăng ký tham gia.");
    }
}
