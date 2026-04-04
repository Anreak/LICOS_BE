using licos_be.DTOs;
using licos_be.DTOs.Score;

namespace licos_be.Interfaces.IServices
{
    public interface IScoreService
    {
        // =====================================================
        // QUERY
        // =====================================================
        Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid judgeId);
        Task<ScorePageDto> GetScorePage(Guid submissionId, Guid judgeId);
        //UC-53: View My Competition Score Detail
        Task<List<MyCompetitionDto>> GetMyCompetitions(Guid userId);
        Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId);

        // =====================================================
        // COMMAND
        // =====================================================
        //UC-38: Grade Submission
        Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request);
        Task<string> UpdateScoreAsync(Guid submissionId, Guid judgeId, ScoreRequestDto request);       
    }
}
