using licos_be.Constants;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using System;

namespace licos_be.Repositories
{
    public class SubmissionRepository : ISubmissionRepository
    {
        private readonly LicosDbContext _context;

        public SubmissionRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task<List<SubmissionListDto>> GetSubmissionList(Guid competitionId, Guid organizerUserId)
        {
            var competitionOwnerId = await _context.Competitions
                .Where(c => c.CompetitionId == competitionId)
                .Select(c => c.CreatedByUserId)
                .FirstOrDefaultAsync();

            var isOwner = competitionOwnerId == organizerUserId;

            var submissions = await _context.Submissions
                .Where(s => s.CompetitionId == competitionId)
                .Select(s => new SubmissionListDto
                {
                    SubmissionId = s.SubmissionId,

                    ParticipationMode = s.Competition.ParticipationModeCode,

                    EvaluationMode = s.Competition.EvaluationModeCode,

                    OwnerName = s.Competition.ParticipationModeCode == "TEAM"
                        ? s.Team.TeamName
                        : s.CompetitionParticipant!.User.FullName,

                    LatestSubmittedAt = s.LatestSubmittedAt,

                    StatusCode = s.StatusCode,

                    //Latest Version
                    LatestVersion = s.SubmissionVersions
                        .OrderByDescending(v => v.CreatedAt)
                        .Select(v => v.VersionLabel)
                        .FirstOrDefault(),

                    // Current Score => lấy điểm của judge được assign chấm
                    CurrentScore = s.JudgeScoreSheets
                        .Where(js => js.JudgeUserId == organizerUserId && js.IsFinalized)
                        .OrderByDescending(js => js.UpdatedAt)
                        .Select(js => (decimal?)js.NormalizedScore)
                        .FirstOrDefault(),

                    IsAssignedToJudge = _context.CompetitionOrganizerJudges
                        .Any(j => j.CompetitionId == competitionId && j.OrganizerUserId == organizerUserId),

                    TotalJudgesRequired = _context.CompetitionOrganizerJudges
                        .Count(j => j.CompetitionId == competitionId),

                    TotalJudgesGraded = _context.JudgeScoreSheets
                        .Count(j => j.SubmissionId == s.SubmissionId && j.IsFinalized),

                    IsCompetitionOwner = isOwner,

                    ParticipantStatusCode = s.TeamId != null
                    ? _context.CompetitionParticipants
                        .Where(p => p.CompetitionId == competitionId
                            && s.Team.TeamMembers
                                .Where(tm => tm.State)
                                .Select(tm => tm.UserId)
                                .Contains(p.UserId))
                        .Any(p =>
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified ||
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn)
                        ? ParticipantRegistrationStatus.Disqualified
                        : ParticipantRegistrationStatus.Approved
                    : s.CompetitionParticipant!.RegistrationStatusCode,

                    IsBlocked =
                // Submission bị block
                s.StatusCode == SubmissionStatus.Disqualified ||
                s.StatusCode == SubmissionStatus.Withdrawn ||

                // Team bị block
                (
                    s.TeamId != null &&
                    _context.CompetitionParticipants
                        .Where(p => p.CompetitionId == competitionId &&
                                    s.Team.TeamMembers
                                        .Where(tm => tm.State)
                                        .Select(tm => tm.UserId)
                                        .Contains(p.UserId))
                        .Any(p =>
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified ||
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn)
                )

                ||

                // Cá nhân bị block
                (
                    s.TeamId == null &&
                    (
                        s.CompetitionParticipant!.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified ||
                        s.CompetitionParticipant!.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn
                    )
                )
                }).ToListAsync();

            return submissions;
        }

        public async Task<SubmissionDetailDto?> GetSubmissionDetail(Guid submissionId)
        {
            return await _context.Submissions
                .Where(s => s.SubmissionId == submissionId)
                .Select(s => new SubmissionDetailDto
                {
                    SubmissionId = s.SubmissionId,
                    Title = s.Title,
                    OwnerType = s.OwnerTypeCode,

                    OwnerName = s.OwnerTypeCode == "TEAM"
                        ? s.Team!.TeamName
                        : s.CompetitionParticipant!.User.FullName,

                    Versions = s.SubmissionVersions.Select(v => new SubmissionVersionDto
                    {
                        VersionId = v.SubmissionVersionId,
                        VersionNumber = v.VersionNumber,
                        FilePath = v.ArtifactPath,
                        SubmittedAt = v.SubmittedAt
                    }).ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task UpdateSubmissionStatus(Guid submissionId, string status)
        {
            var submission = await _context.Submissions.FindAsync(submissionId);

            if (submission != null)
            {
                submission.StatusCode = status;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Submission>> GetByCompetitionIdAsync(Guid competitionId)
        {
            return await _context.Submissions
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync();
        }

        public async Task<Submission?> GetById(Guid submissionId)
        {
            return await _context.Submissions
                 .Include(s => s.SubmissionVersions)
                .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);
        }
    }
}
