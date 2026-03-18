namespace licos_be.Interfaces.IServices
{
    public interface IFinalizeCompetitionService
    {
        Task<object> GetFinalizePreview(Guid competitionId);
        Task FinalizeCompetitionAsync(Guid competitionId, Guid finalizedByUserId);

        Task<List<object>> GetLeaderboardPreview(Guid competitionId);


    }
}
