namespace licos_be.Interfaces.IRepositories
{
    public interface ISubmissionLikeRepository
    {
        Task<Dictionary<Guid, int>> GetLikeCountsByCompetitionAsync(Guid competitionId);
    }
}
