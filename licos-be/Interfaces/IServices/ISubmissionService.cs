using licos_be.DTOs.Submission;

namespace licos_be.Interfaces.IServices;

public interface ISubmissionService
{
    Task<SubmissionResponseDto> CreateSubmissionAsync(Guid userId, CreateSubmissionDto dto);
    Task<SubmissionResponseDto> UpdateSubmissionAsync(Guid userId, Guid submissionId, UpdateSubmissionDto dto);
    Task<SubmissionResponseDto?> GetMySubmissionAsync(Guid userId, Guid competitionId);
    Task<List<SubmissionVersionResponseDto>> GetSubmissionVersionsAsync(Guid userId, Guid submissionId);
}
