using Microsoft.EntityFrameworkCore;
using licos_be.DTOs.Submission;
using licos_be.Interfaces.IServices;
using licos_be.Models;

namespace licos_be.Services;

public class SubmissionService : ISubmissionService
{
    private readonly LicosDblCContext _db;

    public SubmissionService(LicosDblCContext db)
    {
        _db = db;
    }

    // ───────── Create Submission (first time) ─────────
    public async Task<SubmissionResponseDto> CreateSubmissionAsync(Guid userId, CreateSubmissionDto dto)
    {
        // 1) Verify competition exists and submission is open
        var competition = await _db.Competitions
            .FirstOrDefaultAsync(c => c.CompetitionId == dto.CompetitionId)
            ?? throw new InvalidOperationException("Competition not found.");

        var now = DateTime.UtcNow;
        if (now < competition.SubmissionOpenAt)
            throw new InvalidOperationException("Submission period has not started yet.");
        if (now > competition.SubmissionCloseAt)
            throw new InvalidOperationException("Submission deadline has passed.");

        // 2) Verify user is an approved participant
        var participant = await _db.CompetitionParticipants
            .FirstOrDefaultAsync(p =>
                p.CompetitionId == dto.CompetitionId
                && p.UserId == userId
                && p.RegistrationStatusCode == "APPROVED")
            ?? throw new InvalidOperationException("You are not an approved participant in this competition.");

        // 3) Check if user already has a submission for this competition
        var existingSubmission = await _db.Submissions
            .FirstOrDefaultAsync(s =>
                s.CompetitionId == dto.CompetitionId
                && s.CreatedByUserId == userId);

        if (existingSubmission != null)
            throw new InvalidOperationException("You already have a submission for this competition. Use the update endpoint to submit a new version.");

        // 4) Create submission
        var submissionId = Guid.NewGuid();
        var submission = new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = dto.CompetitionId,
            ParticipantId = participant.ParticipantId,
            OwnerTypeCode = "INDIVIDUAL",
            Title = dto.Title,
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            LatestSubmittedAt = now,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // 5) Create first version
        var version = new SubmissionVersion
        {
            SubmissionVersionId = Guid.NewGuid(),
            SubmissionId = submissionId,
            VersionNumber = 1,
            SubmittedByUserId = userId,
            SubmittedAt = now,
            VersionLabel = "v1",
            Title = dto.Title,
            Summary = dto.Summary,
            SourceCodeUrl = dto.SourceCodeUrl,
            DemoUrl = dto.DemoUrl,
            IsValid = true,
            IsLate = now > competition.SubmissionCloseAt,
            CreatedAt = now,
        };

        _db.Submissions.Add(submission);
        _db.SubmissionVersions.Add(version);
        await _db.SaveChangesAsync();

        return MapToResponse(submission, competition.Title, version);
    }

    // ───────── Update Submission (new version) ─────────
    public async Task<SubmissionResponseDto> UpdateSubmissionAsync(Guid userId, Guid submissionId, UpdateSubmissionDto dto)
    {
        // 1) Find the submission
        var submission = await _db.Submissions
            .Include(s => s.Competition)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId)
            ?? throw new InvalidOperationException("Submission not found.");

        // 2) Verify ownership
        if (submission.CreatedByUserId != userId)
            throw new UnauthorizedAccessException("You do not own this submission.");

        // 3) Check deadline
        var now = DateTime.UtcNow;
        if (now > submission.Competition.SubmissionCloseAt)
            throw new InvalidOperationException("Submission deadline has passed.");

        // 4) Create new version
        var newVersionNumber = submission.LastVersionNumber + 1;
        var version = new SubmissionVersion
        {
            SubmissionVersionId = Guid.NewGuid(),
            SubmissionId = submissionId,
            VersionNumber = newVersionNumber,
            SubmittedByUserId = userId,
            SubmittedAt = now,
            VersionLabel = $"v{newVersionNumber}",
            Title = dto.Title,
            Summary = dto.Summary,
            SourceCodeUrl = dto.SourceCodeUrl,
            DemoUrl = dto.DemoUrl,
            ReleaseNotes = dto.ReleaseNotes,
            IsValid = true,
            IsLate = now > submission.Competition.SubmissionCloseAt,
            CreatedAt = now,
        };

        // 5) Update submission header
        submission.Title = dto.Title;
        submission.LastVersionNumber = newVersionNumber;
        submission.LatestSubmittedAt = now;
        submission.UpdatedByUserId = userId;
        submission.UpdatedAt = now;

        _db.SubmissionVersions.Add(version);
        await _db.SaveChangesAsync();

        return MapToResponse(submission, submission.Competition.Title, version);
    }

    // ───────── Get My Submission ─────────
    public async Task<SubmissionResponseDto?> GetMySubmissionAsync(Guid userId, Guid competitionId)
    {
        var submission = await _db.Submissions
            .Include(s => s.Competition)
            .Include(s => s.SubmissionVersions)
            .FirstOrDefaultAsync(s =>
                s.CompetitionId == competitionId
                && s.CreatedByUserId == userId);

        if (submission == null) return null;

        var latestVersion = submission.SubmissionVersions
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefault();

        return MapToResponse(submission, submission.Competition.Title, latestVersion);
    }

    // ───────── Get Submission Versions ─────────
    public async Task<List<SubmissionVersionResponseDto>> GetSubmissionVersionsAsync(Guid userId, Guid submissionId)
    {
        var submission = await _db.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId)
            ?? throw new InvalidOperationException("Submission not found.");

        if (submission.CreatedByUserId != userId)
            throw new UnauthorizedAccessException("You do not own this submission.");

        var versions = await _db.SubmissionVersions
            .Where(v => v.SubmissionId == submissionId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync();

        return versions.Select(MapVersionToDto).ToList();
    }

    // ───────── Mappers ─────────
    private static SubmissionResponseDto MapToResponse(
        Submission submission, string competitionTitle, SubmissionVersion? latestVersion)
    {
        return new SubmissionResponseDto
        {
            SubmissionId = submission.SubmissionId,
            CompetitionId = submission.CompetitionId,
            CompetitionTitle = competitionTitle,
            Title = submission.Title,
            StatusCode = submission.StatusCode,
            LastVersionNumber = submission.LastVersionNumber,
            LatestSubmittedAt = submission.LatestSubmittedAt,
            CreatedAt = submission.CreatedAt,
            LatestVersion = latestVersion != null ? MapVersionToDto(latestVersion) : null,
        };
    }

    private static SubmissionVersionResponseDto MapVersionToDto(SubmissionVersion v)
    {
        return new SubmissionVersionResponseDto
        {
            SubmissionVersionId = v.SubmissionVersionId,
            VersionNumber = v.VersionNumber,
            Title = v.Title,
            Summary = v.Summary,
            SourceCodeUrl = v.SourceCodeUrl,
            DemoUrl = v.DemoUrl,
            ReleaseNotes = v.ReleaseNotes,
            IsValid = v.IsValid,
            IsLate = v.IsLate,
            SubmittedAt = v.SubmittedAt,
            VersionLabel = v.VersionLabel,
        };
    }
}
