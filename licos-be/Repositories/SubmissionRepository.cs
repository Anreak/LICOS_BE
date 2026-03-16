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

        public async Task<List<SubmissionListDto>> GetSubmissionList(Guid competitionId)
        {
            return await _context.Submissions
                .Where(s => s.CompetitionId == competitionId)
                .Select(s => new SubmissionListDto
                {
                    SubmissionId = s.SubmissionId,
                    Title = s.Title,
                    OwnerType = s.OwnerTypeCode,

                    OwnerName = s.OwnerTypeCode == "TEAM"
                        ? s.Team!.TeamName
                        : s.CompetitionParticipant!.User.FullName,

                    LatestSubmittedAt = s.LatestSubmittedAt,
                    StatusCode = s.StatusCode
                })
                .ToListAsync();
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
    }
}
