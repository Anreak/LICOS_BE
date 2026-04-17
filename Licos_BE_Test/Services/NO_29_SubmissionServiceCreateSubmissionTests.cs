using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs.Submission;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;

namespace Licos_BE_Test;

public class NO_29_SubmissionServiceCreateSubmissionTests
{
    [Fact]
    public async Task CreateSubmissionAsync_ValidIndividualSubmission_CreatesSubmissionAndFirstVersion()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Any));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, userId, "APPROVED"));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto
        {
            CompetitionId = competitionId,
            Title = "My first project",
            Summary = "summary",
            SourceCodeUrl = "https://example.com/source",
            DemoUrl = "https://example.com/demo"
        };

        // Act
        var result = await service.CreateSubmissionAsync(userId, dto);

        // Assert
        result.CompetitionId.Should().Be(competitionId);
        result.CompetitionTitle.Should().Be("Test Competition");
        result.Title.Should().Be("My first project");
        result.StatusCode.Should().Be("SUBMITTED");
        result.LastVersionNumber.Should().Be(1);
        result.LatestVersion.Should().NotBeNull();
        result.LatestVersion!.VersionNumber.Should().Be(1);
        result.LatestVersion.Title.Should().Be("My first project");
        result.LatestVersion.Summary.Should().Be("summary");
        result.LatestVersion.SourceCodeUrl.Should().Be("https://example.com/source");
        result.LatestVersion.DemoUrl.Should().Be("https://example.com/demo");
        result.LatestVersion.VersionLabel.Should().Be("v1");
        result.LatestVersion.IsLate.Should().BeFalse();

        var submissions = await context.Submissions.ToListAsync();
        submissions.Should().ContainSingle();
        var savedSubmission = submissions[0];
        savedSubmission.ParticipantId.Should().Be(participantId);
        savedSubmission.TeamId.Should().BeNull();
        savedSubmission.OwnerTypeCode.Should().Be("INDIVIDUAL");
        savedSubmission.CreatedByUserId.Should().Be(userId);

        var versions = await context.SubmissionVersions.ToListAsync();
        versions.Should().ContainSingle();
        versions[0].SubmissionId.Should().Be(savedSubmission.SubmissionId);
    }

    [Fact]
    public async Task CreateSubmissionAsync_CompetitionNotFound_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var dto = new CreateSubmissionDto
        {
            CompetitionId = Guid.NewGuid(),
            Title = "title"
        };

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Không tìm thấy cuộc thi");
    }

    [Fact]
    public async Task CreateSubmissionAsync_CompetitionClosed_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Any, CompetitionStatusCode.Closed));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Cuộc thi đã đóng");
    }

    [Fact]
    public async Task CreateSubmissionAsync_SubmissionNotOpenedYet_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            var competition = CreateCompetition(competitionId, ParticipationMode.Any);
            competition.SubmissionOpenAt = DateTime.UtcNow.AddHours(1);
            competition.SubmissionCloseAt = DateTime.UtcNow.AddHours(2);
            seedContext.Competitions.Add(competition);
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Thời gian nộp bài chưa bắt đầu.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_SubmissionClosed_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            var competition = CreateCompetition(competitionId, ParticipationMode.Any);
            competition.SubmissionOpenAt = DateTime.UtcNow.AddHours(-2);
            competition.SubmissionCloseAt = DateTime.UtcNow.AddMinutes(-1);
            seedContext.Competitions.Add(competition);
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Hạn nộp bài đã hết.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_UserIsNotApprovedParticipant_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter2@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Any));
            seedContext.CompetitionParticipants.Add(CreateParticipant(Guid.NewGuid(), competitionId, userId, "PENDING"));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Bạn không phải là người tham gia tích cực trong cuộc thi này.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_TeamCompetitionWithoutTeamMembership_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter3@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Team));
            seedContext.CompetitionParticipants.Add(CreateParticipant(Guid.NewGuid(), competitionId, userId, "APPROVED"));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Bạn không phải là thành viên của bất kỳ đội nào trong cuộc thi này.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_TeamCompetitionUserNotLeader_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter4@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Team));
            seedContext.CompetitionParticipants.Add(CreateParticipant(Guid.NewGuid(), competitionId, userId, "APPROVED"));
            var team = CreateTeam(teamId, competitionId);
            seedContext.Teams.Add(team);
            seedContext.TeamMembers.Add(CreateTeamMember(teamId, userId, isLeader: false, team));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Chỉ trưởng nhóm mới có thể nộp bài thay mặt nhóm.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_TeamAlreadyHasSubmission_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter5@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Team));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, userId, "APPROVED"));

            var team = CreateTeam(teamId, competitionId);
            seedContext.Teams.Add(team);
            seedContext.TeamMembers.Add(CreateTeamMember(teamId, userId, isLeader: true, team));
            seedContext.Submissions.Add(CreateExistingSubmission(competitionId, userId, participantId, teamId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Nhóm của bạn đã có bài dự thi cho cuộc thi này rồi. Hãy sử dụng điểm cuối cập nhật để gửi phiên bản mới.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_IndividualAlreadyHasSubmission_ThrowsInvalidOperationException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter6@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Any));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, userId, "APPROVED"));
            seedContext.Submissions.Add(CreateExistingSubmission(competitionId, userId, participantId, null));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto { CompetitionId = competitionId, Title = "title" };

        // Act
        Func<Task> act = () => service.CreateSubmissionAsync(userId, dto);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Bạn đã có bài dự thi cho cuộc thi này rồi. Hãy sử dụng điểm cuối cập nhật để gửi phiên bản mới.");
    }

    [Fact]
    public async Task CreateSubmissionAsync_ValidTeamSubmission_CreatesTeamOwnedSubmissionAndVersion()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(TestEntityBuilder.MakeUser(userId, "Submitter", "submitter7@example.com"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, ParticipationMode.Team));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, userId, "APPROVED"));

            var team = CreateTeam(teamId, competitionId);
            seedContext.Teams.Add(team);
            seedContext.TeamMembers.Add(CreateTeamMember(teamId, userId, isLeader: true, team));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);
        var dto = new CreateSubmissionDto
        {
            CompetitionId = competitionId,
            Title = "Team Project",
            Summary = "team summary",
            SourceCodeUrl = "https://example.com/team-source",
            DemoUrl = "https://example.com/team-demo"
        };

        // Act
        var result = await service.CreateSubmissionAsync(userId, dto);

        // Assert
        result.StatusCode.Should().Be("SUBMITTED");
        result.Title.Should().Be("Team Project");
        result.LastVersionNumber.Should().Be(1);
        result.LatestVersion.Should().NotBeNull();

        var savedSubmission = await context.Submissions.SingleAsync();
        savedSubmission.OwnerTypeCode.Should().Be("TEAM");
        savedSubmission.TeamId.Should().Be(teamId);
        savedSubmission.ParticipantId.Should().Be(participantId);

        var savedVersion = await context.SubmissionVersions.SingleAsync();
        savedVersion.SubmissionId.Should().Be(savedSubmission.SubmissionId);
        savedVersion.VersionNumber.Should().Be(1);
        savedVersion.IsValid.Should().BeTrue();
        savedVersion.IsLate.Should().BeFalse();
    }


    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    private static Competition CreateCompetition(
        Guid competitionId,
        string participationModeCode,
        string? statusCode = null)
    {
        var now = DateTime.UtcNow;
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = Guid.NewGuid().ToString("N")[..8],
            Title = "Test Competition",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode ?? CompetitionStatusCode.Open,
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "ORG",
            RegistrationOpenAt = now.AddDays(-7),
            RegistrationCloseAt = now.AddDays(-1),
            SubmissionOpenAt = now.AddHours(-1),
            SubmissionCloseAt = now.AddHours(2),
            ExpectedResultsPublishedAt = now.AddDays(7),
            MentorReviewStatusCode = "NONE",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static CompetitionParticipant CreateParticipant(
        Guid participantId,
        Guid competitionId,
        Guid userId,
        string registrationStatusCode)
    {
        return new CompetitionParticipant
        {
            ParticipantId = participantId,
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = registrationStatusCode,
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Team CreateTeam(Guid teamId, Guid competitionId)
    {
        return new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            TeamName = "Team A",
            Status = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static TeamMember CreateTeamMember(Guid teamId, Guid userId, bool isLeader, Team team)
    {
        return new TeamMember
        {
            TeamId = teamId,
            UserId = userId,
            State = true,
            IsLeader = isLeader,
            JoinedAt = DateTime.UtcNow,
            Team = team
        };
    }

    private static Submission CreateExistingSubmission(
        Guid competitionId,
        Guid userId,
        Guid participantId,
        Guid? teamId)
    {
        var now = DateTime.UtcNow;
        return new Submission
        {
            SubmissionId = Guid.NewGuid(),
            CompetitionId = competitionId,
            ParticipantId = participantId,
            TeamId = teamId,
            OwnerTypeCode = teamId.HasValue ? "TEAM" : "INDIVIDUAL",
            Title = "Existing submission",
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            LatestSubmittedAt = now,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }
}
