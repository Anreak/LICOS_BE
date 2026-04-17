using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class CompetitionServiceP0Tests
{
    private readonly Mock<ICompetitionRepository> _repoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<ILogger<CompetitionService>> _loggerMock = new();
    private readonly CompetitionService _service;
    private readonly Guid _currentUserId = Guid.NewGuid();
    private readonly DateTime _nowUtc = P0TestHelpers.UtcNowRounded();

    public CompetitionServiceP0Tests()
    {
        var txMock = new Mock<IDbContextTransaction>();
        txMock.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        txMock.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        txMock.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        _repoMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(txMock.Object);
        _repoMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repoMock
            .Setup(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repoMock
            .Setup(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([_currentUserId]);
        _repoMock
            .Setup(x => x.GetCommittedPrizeMonetaryTotalAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0m);
        _repoMock
            .Setup(x => x.CountParticipatingTeamsViolatingTeamSizeAsync(
                It.IsAny<Guid>(),
                It.IsAny<byte?>(),
                It.IsAny<byte?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repoMock
            .Setup(x => x.CountActiveTeamsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repoMock
            .Setup(x => x.GetActiveScoringCriteriaWeightsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([100m]);
        _repoMock
            .Setup(x => x.GetScoringCriteriaEntitiesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repoMock
            .Setup(x => x.GetActiveParticipantUserIdsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repoMock
            .Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition =>
            {
                competition.RowVersion ??= [1, 2, 3, 4, 5, 6, 7, 8];
            });

        _notificationMock
            .Setup(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _notificationMock
            .Setup(x => x.NotifyAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        _service = new CompetitionService(
            _repoMock.Object,
            _notificationMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CreateDraftAsync_ValidRequest_CreatesDraftWithNotRequestedReview()
    {
        Competition? captured = null;
        _repoMock.Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition =>
            {
                competition.RowVersion ??= [1, 2, 3, 4, 5, 6, 7, 8];
                captured = competition;
            });

        var request = P0TestHelpers.BuildValidUpsertRequest(_nowUtc);

        var response = await _service.CreateDraftAsync(_currentUserId, request, CancellationToken.None);

        response.StatusCode.Should().Be("DRAFT");
        response.MentorReviewStatusCode.Should().Be("NOT_REQUESTED");
        captured.Should().NotBeNull();
        captured!.ResultsPublishedAt.Should().BeNull();
        captured.AppealCloseAt.Should().BeNull();
    }

    [Fact]
    public async Task CreateDraftAsync_MissingExpectedResultsPublishedAt_Returns400()
    {
        var request = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc),
            expectedResultsPublishedAt: DateTime.MinValue);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.CreateDraftAsync(_currentUserId, request, CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "Thời gian dự kiến công bố kết quả");
    }

    [Fact]
    public async Task CreateDraftAsync_NonPositiveAppealReceptionDays_Returns400()
    {
        var request = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc),
            appealReceptionDays: 0);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.CreateDraftAsync(_currentUserId, request, CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "Số ngày tiếp nhận khiếu nại");
    }

    [Fact]
    public async Task CreateDraftAsync_TeamWithNonPositiveMaxTeams_Returns400()
    {
        var request = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc),
            maxTeams: 0);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.CreateDraftAsync(_currentUserId, request, CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "Giới hạn số lượng đội tối đa");
    }

    [Fact]
    public async Task CreateDraftAsync_IndividualModeWithMaxTeams_CanonicalizesToNull()
    {
        Competition? captured = null;
        _repoMock.Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition =>
            {
                competition.RowVersion ??= [1, 2, 3, 4, 5, 6, 7, 8];
                captured = competition;
            });

        var request = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(
                _nowUtc,
                participationModeCode: "INDIVIDUAL",
                evaluationModeCode: "LIKE_ONLY",
                maxTeams: null),
            participationModeCode: "INDIVIDUAL",
            minTeamMembers: null,
            maxTeamMembers: null,
            maxTeams: 99);

        var response = await _service.CreateDraftAsync(_currentUserId, request, CancellationToken.None);

        response.MaxTeams.Should().BeNull();
        captured.Should().NotBeNull();
        captured!.MaxTeams.Should().BeNull();
    }

    [Fact]
    public async Task SubmitMentorReviewAsync_MissingBanner_Returns400()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            mentorReviewStatusCode: "NOT_REQUESTED",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.SubmitMentorReviewAsync(competition.CompetitionId, _currentUserId, null, CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "BannerId");
    }

    [Fact]
    public async Task SubmitMentorReviewAsync_LabCompetition_MovesToPendingMentorReview()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            mentorReviewStatusCode: "NOT_REQUESTED",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY",
            fundingSourceCode: "LAB");
        competition.BannerId = Guid.NewGuid();

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock.Setup(x => x.GetMediaByIdAsync(competition.BannerId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Media
            {
                MediaId = competition.BannerId.Value,
                CompetitionId = competition.CompetitionId,
                Type = "image"
            });

        var response = await _service.SubmitMentorReviewAsync(
            competition.CompetitionId,
            _currentUserId,
            "Gui review",
            CancellationToken.None);

        response.StatusCode.Should().Be("PENDING_MENTOR_REVIEW");
        response.MentorReviewStatusCode.Should().Be("PENDING");
    }

    [Fact]
    public async Task SubmitMentorReviewAsync_SelfRaisedCompetition_MovesToRegistrationOpen()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            mentorReviewStatusCode: "NOT_REQUESTED",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY",
            fundingSourceCode: "SELF_RAISED");
        competition.BannerId = Guid.NewGuid();

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock.Setup(x => x.GetMediaByIdAsync(competition.BannerId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Media
            {
                MediaId = competition.BannerId.Value,
                CompetitionId = competition.CompetitionId,
                Type = "image"
            });

        var response = await _service.SubmitMentorReviewAsync(
            competition.CompetitionId,
            _currentUserId,
            null,
            CancellationToken.None);

        response.StatusCode.Should().Be("REGISTRATION_OPEN");
        response.MentorReviewStatusCode.Should().Be("PENDING");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_StaleVersionToken_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(Guid.NewGuid(), _currentUserId, _nowUtc);
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = P0TestHelpers.BuildValidUpsertRequest(_nowUtc),
            Criteria = BuildValidCriteria(),
            ExpectedVersionToken = Convert.ToBase64String([99, 98, 97, 96, 95, 94, 93, 92])
        };

        var action = async () => await _service.UpdateCompetitionConfigurationAsync(
            competition.CompetitionId,
            _currentUserId,
            request,
            CancellationToken.None);
        await action.Should().ThrowAsync<CompetitionConcurrencyException>();
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_SubmissionDriveUrlChangedOutsideDraft_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "REGISTRATION_OPEN",
            evaluationModeCode: "LIKE_ONLY");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var settings = BuildSettingsFromCompetition(
            competition,
            submissionDriveUrl: "https://drive.example.com/new");

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = [],
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status409Conflict,
            "SUBMISSION_DRIVE_URL_LOCKED_AFTER_DRAFT");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_BannerChangedOutsideDraft_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "REGISTRATION_OPEN",
            evaluationModeCode: "LIKE_ONLY");
        var bannerId = Guid.NewGuid();

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock.Setup(x => x.GetMediaByIdAsync(bannerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Media
            {
                MediaId = bannerId,
                CompetitionId = competition.CompetitionId,
                Type = "image"
            });

        var settings = BuildSettingsFromCompetition(
            competition,
            bannerId: bannerId);

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = [],
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status409Conflict,
            "BANNER_LOCKED_AFTER_DRAFT");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_TeamRulesChangedFromSubmissionOpen_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "SUBMISSION_OPEN",
            evaluationModeCode: "LIKE_ONLY",
            maxTeams: 20);
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var settings = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc, evaluationModeCode: "LIKE_ONLY", maxTeams: 20),
            maxTeams: 10);

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = [],
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status409Conflict,
            "TEAM_SIZE_RULE_LOCKED_AFTER_SUBMISSION_OPEN");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_TightenMaxTeamsBelowActiveTeams_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "REGISTRATION_OPEN",
            evaluationModeCode: "LIKE_ONLY",
            maxTeams: 10);
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock
            .Setup(x => x.CountActiveTeamsAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(6);

        var settings = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc, evaluationModeCode: "LIKE_ONLY", maxTeams: 10),
            maxTeams: 5);

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = [],
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status409Conflict,
            "TEAM_SIZE_RULE_TIGHTENING_CONFLICT");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_OrganizerScoringWithoutJudges_Returns400()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            evaluationModeCode: "ORGANIZER_ONLY");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var settings = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc, evaluationModeCode: "ORGANIZER_ONLY"),
            organizerJudgeUserIds: []);

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = BuildValidCriteria(),
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "ORGANIZER_JUDGES_REQUIRED_FOR_SCORING");
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_LikeOnlyCriteriaPayload_ClearsExistingCriteria()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            evaluationModeCode: "ORGANIZER_ONLY",
            maxTeams: 5);
        var existingCriteria = new List<ScoringCriterion>
        {
            new()
            {
                CriterionId = Guid.NewGuid(),
                CompetitionId = competition.CompetitionId,
                CriterionCode = "C1",
                CriterionName = "Criterion 1",
                MaxScore = 100,
                WeightPct = 100,
                SortOrder = 1,
                IsActive = true,
                CreatedAt = _nowUtc
            }
        };

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock.Setup(x => x.GetScoringCriteriaEntitiesAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCriteria);

        var settings = BuildSettingsFromCompetition(
            competition,
            evaluationModeCode: "LIKE_ONLY",
            organizerWeightPct: 0,
            likeWeightPct: 100,
            votingOpenAt: competition.SubmissionCloseAt.AddHours(1),
            votingCloseAt: competition.SubmissionCloseAt.AddHours(2));

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = BuildValidCriteria(),
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        var response = await _service.UpdateCompetitionConfigurationAsync(
            competition.CompetitionId,
            _currentUserId,
            request,
            CancellationToken.None);

        response.EvaluationModeCode.Should().Be("LIKE_ONLY");
        _repoMock.Verify(
            x => x.RemoveScoringCriteria(It.Is<IEnumerable<ScoringCriterion>>(criteria => criteria.Count() == 1)),
            Times.Once);
        _repoMock.Verify(x => x.AddScoringCriteria(It.IsAny<IEnumerable<ScoringCriterion>>()), Times.Never);
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_VotingCloseAfterExpectedResults_Returns400()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            evaluationModeCode: "LIKE_ONLY");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        _repoMock.Setup(x => x.GetScoringCriteriaEntitiesAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var settings = BuildRequest(
            P0TestHelpers.BuildValidUpsertRequest(_nowUtc, evaluationModeCode: "LIKE_ONLY"),
            votingCloseAt: _nowUtc.AddDays(30),
            expectedResultsPublishedAt: _nowUtc.AddDays(20));

        var request = new CompetitionConfigurationUpdateRequest
        {
            Settings = settings,
            Criteria = [],
            ExpectedVersionToken = Convert.ToBase64String(competition.RowVersion)
        };

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.UpdateCompetitionConfigurationAsync(
                competition.CompetitionId,
                _currentUserId,
                request,
                CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "Thời gian đóng bình chọn");
    }

    [Fact]
    public async Task DeleteOrCancelAsync_NonDraftPendingReview_CancelsAndWithdrawsReviewRequest()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "REGISTRATION_OPEN",
            mentorReviewStatusCode: "PENDING",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var result = await _service.DeleteOrCancelAsync(
            competition.CompetitionId,
            _currentUserId,
            CancellationToken.None);

        result.IsDeleted.Should().BeFalse();
        result.Competition.Should().NotBeNull();
        result.Competition!.StatusCode.Should().Be("CANCELLED");
        result.Competition.MentorReviewStatusCode.Should().Be("NOT_REQUESTED");
    }

    [Fact]
    public async Task DeleteOrCancelAsync_DraftCompetition_DeletesHard()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "DRAFT",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var result = await _service.DeleteOrCancelAsync(
            competition.CompetitionId,
            _currentUserId,
            CancellationToken.None);

        result.IsDeleted.Should().BeTrue();
        result.Competition.Should().BeNull();
        _repoMock.Verify(x => x.RemoveCompetition(competition), Times.Once);
    }

    [Fact]
    public async Task MentorApproveAsync_ReviewNotPending_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "PENDING_MENTOR_REVIEW",
            mentorReviewStatusCode: "APPROVED");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorApproveAsync(competition.CompetitionId, Guid.NewGuid(), null, CancellationToken.None),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task MentorApproveAsync_TerminalLifecycleState_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "CANCELLED",
            mentorReviewStatusCode: "PENDING");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorApproveAsync(competition.CompetitionId, Guid.NewGuid(), null, CancellationToken.None),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task MentorApproveAsync_LabPendingReview_OpensRegistrationAndMarksApproved()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "PENDING_MENTOR_REVIEW",
            mentorReviewStatusCode: "PENDING",
            fundingSourceCode: "LAB");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var response = await _service.MentorApproveAsync(
            competition.CompetitionId,
            Guid.NewGuid(),
            "OK",
            CancellationToken.None);

        response.StatusCode.Should().Be("REGISTRATION_OPEN");
        response.MentorReviewStatusCode.Should().Be("APPROVED");
        response.ApprovedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task MentorRejectAsync_MissingReason_Returns400()
    {
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorRejectAsync(Guid.NewGuid(), Guid.NewGuid(), "   ", CancellationToken.None),
            StatusCodes.Status400BadRequest,
            "Lý do");
    }

    [Fact]
    public async Task MentorRejectAsync_SelfRaisedCompetition_PausesAndMarksRejected()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "REGISTRATION_OPEN",
            mentorReviewStatusCode: "PENDING",
            fundingSourceCode: "SELF_RAISED");
        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var response = await _service.MentorRejectAsync(
            competition.CompetitionId,
            Guid.NewGuid(),
            "Reject",
            CancellationToken.None);

        response.StatusCode.Should().Be("PAUSED");
        response.PreviousStatusCode.Should().Be("REGISTRATION_OPEN");
        response.PauseReason.Should().Be("Reject");
        response.MentorReviewStatusCode.Should().Be("REJECTED");
    }

    [Fact]
    public async Task MentorSuspendAsync_ValidStatus_PausesCompetition()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "JUDGING",
            mentorReviewStatusCode: "APPROVED",
            participationModeCode: "INDIVIDUAL",
            evaluationModeCode: "LIKE_ONLY");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var response = await _service.MentorSuspendAsync(
            competition.CompetitionId,
            Guid.NewGuid(),
            "Suspend",
            CancellationToken.None);

        response.StatusCode.Should().Be("PAUSED");
        response.PreviousStatusCode.Should().Be("JUDGING");
        response.PausedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task MentorSuspendAsync_AlreadyPaused_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "PAUSED");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorSuspendAsync(competition.CompetitionId, Guid.NewGuid(), null, CancellationToken.None),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task MentorContinueAsync_NotPaused_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "JUDGING");

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorContinueAsync(competition.CompetitionId, Guid.NewGuid(), null, CancellationToken.None),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task MentorContinueAsync_MissingPreviousStatus_Returns409()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "PAUSED");
        competition.PreviousStatusCode = null;

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => _service.MentorContinueAsync(competition.CompetitionId, Guid.NewGuid(), null, CancellationToken.None),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task MentorContinueAsync_ValidPausedCompetition_ResumesToPreviousStatus()
    {
        var competition = P0TestHelpers.BuildCompetitionEntity(
            Guid.NewGuid(),
            _currentUserId,
            _nowUtc,
            statusCode: "PAUSED");
        competition.PreviousStatusCode = "JUDGING";
        competition.PausedAt = _nowUtc.AddMinutes(-30);
        competition.PauseReason = "Maintenance";

        _repoMock.Setup(x => x.GetCompetitionAsync(competition.CompetitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        var response = await _service.MentorContinueAsync(
            competition.CompetitionId,
            Guid.NewGuid(),
            "Resume",
            CancellationToken.None);

        response.StatusCode.Should().Be("JUDGING");
        response.PreviousStatusCode.Should().BeNull();
        response.PausedAt.Should().BeNull();
        response.PauseReason.Should().BeNull();
    }

    private static IReadOnlyCollection<ScoringCriterionUpsertRequest> BuildValidCriteria()
    {
        return
        [
            new ScoringCriterionUpsertRequest
            {
                CriterionCode = "CRIT_1",
                CriterionName = "Tieu chi 1",
                Description = "Mo ta",
                MaxScore = 100,
                WeightPct = 100,
                SortOrder = 1,
                IsActive = true
            }
        ];
    }

    private static CompetitionUpsertRequest BuildRequest(
        CompetitionUpsertRequest source,
        string? participationModeCode = null,
        string? evaluationModeCode = null,
        string? submissionDriveUrl = null,
        Guid? bannerId = null,
        IReadOnlyCollection<Guid>? organizerJudgeUserIds = null,
        decimal? organizerWeightPct = null,
        decimal? likeWeightPct = null,
        byte? minTeamMembers = null,
        byte? maxTeamMembers = null,
        int? maxTeams = null,
        DateTime? votingOpenAt = null,
        DateTime? expectedResultsPublishedAt = null,
        DateTime? votingCloseAt = null,
        int? appealReceptionDays = null)
    {
        return new CompetitionUpsertRequest
        {
            CompetitionCode = source.CompetitionCode,
            Title = source.Title,
            Summary = source.Summary,
            Description = source.Description,
            RulesText = source.RulesText,
            SubmissionDriveUrl = submissionDriveUrl ?? source.SubmissionDriveUrl,
            BannerId = bannerId ?? source.BannerId,
            OrganizerJudgeUserIds = organizerJudgeUserIds ?? source.OrganizerJudgeUserIds,
            ParticipationModeCode = participationModeCode ?? source.ParticipationModeCode,
            EvaluationModeCode = evaluationModeCode ?? source.EvaluationModeCode,
            FundingSourceCode = source.FundingSourceCode,
            TotalBudgetVnd = source.TotalBudgetVnd,
            OrganizerWeightPct = organizerWeightPct ?? source.OrganizerWeightPct,
            LikeWeightPct = likeWeightPct ?? source.LikeWeightPct,
            MinTeamMembers = minTeamMembers ?? source.MinTeamMembers,
            MaxTeamMembers = maxTeamMembers ?? source.MaxTeamMembers,
            MaxTeams = maxTeams ?? source.MaxTeams,
            RegistrationOpenAt = source.RegistrationOpenAt,
            RegistrationCloseAt = source.RegistrationCloseAt,
            SubmissionOpenAt = source.SubmissionOpenAt,
            SubmissionCloseAt = source.SubmissionCloseAt,
            VotingOpenAt = votingOpenAt ?? source.VotingOpenAt,
            VotingCloseAt = votingCloseAt ?? source.VotingCloseAt,
            ExpectedResultsPublishedAt = expectedResultsPublishedAt ?? source.ExpectedResultsPublishedAt,
            AppealReceptionDays = appealReceptionDays ?? source.AppealReceptionDays
        };
    }

    private static CompetitionUpsertRequest BuildSettingsFromCompetition(
        Competition competition,
        string? participationModeCode = null,
        string? evaluationModeCode = null,
        string? submissionDriveUrl = null,
        Guid? bannerId = null,
        IReadOnlyCollection<Guid>? organizerJudgeUserIds = null,
        decimal? organizerWeightPct = null,
        decimal? likeWeightPct = null,
        byte? minTeamMembers = null,
        byte? maxTeamMembers = null,
        int? maxTeams = null,
        DateTime? votingOpenAt = null,
        DateTime? votingCloseAt = null)
    {
        return new CompetitionUpsertRequest
        {
            CompetitionCode = competition.CompetitionCode,
            Title = competition.Title,
            Summary = competition.Summary,
            Description = competition.Description,
            RulesText = competition.RulesText,
            SubmissionDriveUrl = submissionDriveUrl ?? competition.SubmissionDriveUrl,
            BannerId = bannerId ?? competition.BannerId,
            OrganizerJudgeUserIds = organizerJudgeUserIds
                                     ?? competition.CompetitionOrganizerJudges.Select(x => x.OrganizerUserId).ToList(),
            ParticipationModeCode = participationModeCode ?? competition.ParticipationModeCode,
            EvaluationModeCode = evaluationModeCode ?? competition.EvaluationModeCode,
            FundingSourceCode = competition.FundingSourceCode,
            TotalBudgetVnd = competition.TotalBudgetVnd,
            OrganizerWeightPct = organizerWeightPct ?? competition.OrganizerWeightPct,
            LikeWeightPct = likeWeightPct ?? competition.LikeWeightPct,
            MinTeamMembers = minTeamMembers ?? competition.MinTeamMembers,
            MaxTeamMembers = maxTeamMembers ?? competition.MaxTeamMembers,
            MaxTeams = maxTeams ?? competition.MaxTeams,
            RegistrationOpenAt = competition.RegistrationOpenAt,
            RegistrationCloseAt = competition.RegistrationCloseAt,
            SubmissionOpenAt = competition.SubmissionOpenAt,
            SubmissionCloseAt = competition.SubmissionCloseAt,
            VotingOpenAt = votingOpenAt ?? competition.VotingOpenAt,
            VotingCloseAt = votingCloseAt ?? competition.VotingCloseAt,
            ExpectedResultsPublishedAt = competition.ExpectedResultsPublishedAt,
            AppealReceptionDays = competition.AppealReceptionDays
        };
    }
}
