using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IScoreRepository
    {
        Task SaveScoreSheet(JudgeScoreSheet sheet);

        Task SaveScoreItems(List<JudgeScoreItem> items);
    }
}
