using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using licos_be.DTOs;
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

        // =========================
        // TRANSACTION
        // =========================
        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

        // =========================
        // SCORE SHEET
        // =========================
        public async Task SaveScoreSheet(JudgeScoreSheet sheet)
        {
            await _context.JudgeScoreSheets.AddAsync(sheet);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateScoreSheet(JudgeScoreSheet sheet)
        {
            _context.JudgeScoreSheets.Update(sheet);
            await _context.SaveChangesAsync();
        }

        public async Task<JudgeScoreSheet?> GetScoreSheet(Guid submissionId, Guid judgeId)
        {
            return await _context.JudgeScoreSheets
                .FirstOrDefaultAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.JudgeUserId == judgeId);
        }

        public async Task<JudgeScoreSheet?> GetJudgeScoreSheet(Guid submissionId, Guid competitionId)
        {
            return await _context.JudgeScoreSheets
                .FirstOrDefaultAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.CompetitionId == competitionId &&
                    x.IsFinalized);
        }

        // =========================
        // SCORE ITEMS
        // =========================
        public async Task SaveScoreItems(List<JudgeScoreItem> items)
        {
            await _context.JudgeScoreItems.AddRangeAsync(items);
            await _context.SaveChangesAsync();
        }

        public async Task<List<JudgeScoreItem>> GetScoreItems(Guid sheetId)
        {
            return await _context.JudgeScoreItems
                .Where(x => x.JudgeScoreSheetId == sheetId)
                .ToListAsync();
        }

        public async Task DeleteScoreItems(Guid sheetId)
        {
            var items = await _context.JudgeScoreItems
                .Where(x => x.JudgeScoreSheetId == sheetId)
                .ToListAsync();

            _context.JudgeScoreItems.RemoveRange(items);
            await _context.SaveChangesAsync();
        }

        // =========================
        // CRITERIA
        // =========================
        public async Task<List<ScoringCriterion>> GetCriteriaByCompetition(Guid competitionId)
        {
            return await _context.ScoringCriteria
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .ToListAsync();
        }

        // =========================
        // SUBMISSION DETAIL
        // =========================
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

        public async Task<List<JudgeGradingStatusDto>> GetJudgeGradingStatus(Guid submissionId, Guid competitionId)
        {
            // all assigned judges
            var judges = await _context.CompetitionOrganizerJudges
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => x.OrganizerUserId)
                .ToListAsync();

            // judges đã chấm
            var graded = await _context.JudgeScoreSheets
                .Where(x => x.SubmissionId == submissionId && x.IsFinalized)
                .Select(x => x.JudgeUserId)
                .ToListAsync();

            // join user
            var result = await _context.Users
                .Where(u => judges.Contains(u.UserId))
                .Select(u => new JudgeGradingStatusDto
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    IsGraded = graded.Contains(u.UserId)
                })
                .OrderByDescending(x => x.IsGraded)
                .ToListAsync();

            return result;
        }

        // =========================
        // USER / COMPETITION
        // =========================
        public async Task<List<Competition>> GetMyCompetitions(Guid userId)
        {
            return await _context.Competitions
                .Where(c => c.CompetitionParticipants
                    .Any(cp => cp.UserId == userId))
                .ToListAsync();
        }


        public async Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId)
        {
            // 1. Submission
            var submission = await _context.Submissions
                .Where(s => s.CompetitionId == competitionId &&
                            (s.CreatedByUserId == userId
                             || (s.TeamId != null
                                 && s.Team.TeamMembers.Any(tm => tm.UserId == userId && tm.State))))
                .Select(s => new { s.SubmissionId, s.Title, AppealCloseAt = s.Competition.AppealCloseAt })
                .FirstOrDefaultAsync();

            if (submission == null) return null;

            // 2. Official score
            var official = await _context.OfficialScores
                .Where(o => o.SubmissionId == submission.SubmissionId)
                .Select(o => new
                {
                    o.OrganizerRawScore,
                    o.OrganizerNormalizedScore,
                    o.LikeCount,
                    o.LikeNormalizedScore,
                    o.FinalScore,
                    o.RankNumber
                })
                .FirstOrDefaultAsync();

            // 3. Criteria score (avg from judges)
            var criteriaScores = await _context.JudgeScoreItems
                .Where(i => i.JudgeScoreSheet.SubmissionId == submission.SubmissionId)
                .GroupBy(i => new { i.CriterionId, i.Criterion.CriterionName })
                .Select(g => new MyCriterionScoreDto
                {
                    CriterionId = g.Key.CriterionId,
                    CriterionName = g.Key.CriterionName,
                    RawScore = g.Average(x => x.RawScore)
                })
                .ToListAsync();

            return new MyCompetitionScoreDto
            {
                SubmissionId = submission.SubmissionId,
                Title = submission.Title,
                AppealCloseAt = submission.AppealCloseAt,

                OrganizerRawScore = official?.OrganizerRawScore ?? 0,
                OrganizerNormalizedScore = official?.OrganizerNormalizedScore ?? 0,
                LikeCount = official?.LikeCount ?? 0,
                LikeNormalizedScore = official?.LikeNormalizedScore ?? 0,
                FinalScore = official?.FinalScore ?? 0,
                RankNumber = official?.RankNumber,

                CriteriaScores = criteriaScores
            };
        }
    }
}
