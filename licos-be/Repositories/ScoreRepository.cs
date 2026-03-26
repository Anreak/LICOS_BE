using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;

namespace licos_be.Repositories
{
    public class ScoreRepository : IScoreRepository
    {
        private readonly LicosDbContext _context;

        public ScoreRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task SaveScoreSheet(JudgeScoreSheet sheet)
        {
            await _context.JudgeScoreSheets.AddAsync(sheet);
            await _context.SaveChangesAsync();
        }

        public async Task SaveScoreItems(List<JudgeScoreItem> items)
        {
            await _context.JudgeScoreItems.AddRangeAsync(items);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateScoreSheet(JudgeScoreSheet sheet)
        {
            _context.JudgeScoreSheets.Update(sheet);
            await _context.SaveChangesAsync();
        }

        public async Task<List<ScoringCriterion>> GetCriteriaByCompetition(Guid competitionId)
        {
            return await _context.ScoringCriteria
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .ToListAsync();
        }

        public async Task<JudgeScoreSheet?> GetScoreSheet(Guid submissionId, Guid judgeId)
        {
            return await _context.JudgeScoreSheets
                .FirstOrDefaultAsync(x => x.SubmissionId == submissionId && x.JudgeUserId == judgeId);
        }

        public async Task<List<JudgeScoreItem>> GetScoreItems(Guid sheetId)
        {
            return await _context.JudgeScoreItems
                .Where(x => x.JudgeScoreSheetId == sheetId)
                .ToListAsync();
        }

        public async Task<ScoreSubmissionDetailDto?> GetScoreSubmissionDetail(Guid submissionId)
        {
            return await _context.Submissions
                .Where(s => s.SubmissionId == submissionId)
                .Select(s => new ScoreSubmissionDetailDto
                {
                    SubmissionId = s.SubmissionId,
                    Title = s.Title,
                    SubmittedAt = s.LatestSubmittedAt,

                    Summary = s.SubmissionVersions
                        .OrderByDescending(v => v.VersionNumber)
                        .Select(v => v.Summary)
                        .FirstOrDefault(),

                    SourceCodeUrl = s.SubmissionVersions
                        .OrderByDescending(v => v.VersionNumber)
                        .Select(v => v.SourceCodeUrl)
                        .FirstOrDefault(),

                    DemoUrl = s.SubmissionVersions
                        .OrderByDescending(v => v.VersionNumber)
                        .Select(v => v.DemoUrl)
                        .FirstOrDefault(),

                    ArtifactPath = s.SubmissionVersions
                        .OrderByDescending(v => v.VersionNumber)
                        .Select(v => v.ArtifactPath)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();
        }
        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }
    }
}
