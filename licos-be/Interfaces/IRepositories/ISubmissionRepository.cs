using licos_be.DTOs.Score;
using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface ISubmissionRepository
    {
        Task<List<SubmissionListDto>> GetSubmissionList(Guid competitionId, Guid organizerUserId);

        Task<SubmissionDetailDto?> GetSubmissionDetail(Guid submissionId);

        Task UpdateSubmissionStatus(Guid submissionId, string status);

        Task<List<Submission>> GetByCompetitionIdAsync(Guid competitionId);

        Task<Submission?> GetById(Guid submissionId);
    }
}
