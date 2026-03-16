using licos_be.DTOs.Score;

namespace licos_be.Interfaces.IRepositories
{
    public interface ISubmissionRepository
    {
        Task<List<SubmissionListDto>> GetSubmissionList(Guid competitionId);

        Task<SubmissionDetailDto?> GetSubmissionDetail(Guid submissionId);

        Task UpdateSubmissionStatus(Guid submissionId, string status);

    }
}
