using licos_be.DTOs;
using licos_be.DTOs.Score;

namespace licos_be.Interfaces.IServices
{
    public interface IScoreService
    {
        Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request);
    }
}
