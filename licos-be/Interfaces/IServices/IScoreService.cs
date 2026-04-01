using licos_be.DTOs;
using licos_be.DTOs.Score;

namespace licos_be.Interfaces.IServices
{
    public interface IScoreService
    {
        Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid judgeId);
        Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request);
        Task<ScorePageDto> GetScorePage(Guid submissionId, Guid judgeId);
        Task<List<MyCompetitionDto>> GetMyCompetitions(Guid userId);
        Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId);
        Task<string> UpdateScoreAsync(Guid submissionId, Guid judgeId, ScoreRequestDto request);
    }
}
