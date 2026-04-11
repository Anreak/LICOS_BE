using licos_be.Constants;
using licos_be.DTOs.FinalizeCompetition;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services
{
    public class FinalizeCompetitionService : IFinalizeCompetitionService
    {
        private readonly IFinalizeRepository _repo;

        public FinalizeCompetitionService(IFinalizeRepository repo)
        {
            _repo = repo;
        }

        public async Task<FinalizeCompetitionResultDto> FinalizeAsync(Guid competitionId, Guid userId)
        {
            var competition = await _repo.GetByIdAsync(competitionId);

            // A1 - Not found
            if (competition == null)
                throw new KeyNotFoundException("Competition not found.");

            // A2 - Not owner
            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Access denied.");

            // A3 - Already closed
            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Competition has already been finalized.");

            // A4 - Invalid state
            var validStates = new[]
            {
                CompetitionStatusCode.VotingClosed,
                CompetitionStatusCode.Result_Published
            };

            if (!validStates.Contains(competition.StatusCode))
                throw new InvalidOperationException("Competition is not ready to be finalized.");

            // A5 - Incomplete processes
            var hasSubmissions = competition.Submissions.Any();
            var hasParticipants = competition.CompetitionParticipants.Any();

            if (!hasSubmissions || !hasParticipants)
                throw new InvalidOperationException("Cannot finalize competition due to incomplete processes.");

            // FINALIZE
            competition.PreviousStatusCode = competition.StatusCode;
            competition.StatusCode = CompetitionStatusCode.Closed;
            competition.ClosedAt = DateTime.UtcNow;
            competition.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();

            return new FinalizeCompetitionResultDto
            {
                CompetitionId = competition.CompetitionId,
                StatusCode = competition.StatusCode,
                ClosedAt = competition.ClosedAt.Value
            };
        }
    }
}