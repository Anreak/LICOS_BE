using licos_be.DTOs;

namespace licos_be.Interfaces.Services;

public interface ICompetitionCommentService
{
    Task<IReadOnlyCollection<CompetitionCommentResponse>> ListAsync(
        Guid competitionId,
        Guid? currentUserId,
        CancellationToken cancellationToken);

    Task<CompetitionCommentResponse> CreateAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionCommentCreateRequest request,
        CancellationToken cancellationToken);
}
