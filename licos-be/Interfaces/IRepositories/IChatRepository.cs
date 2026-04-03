using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IChatRepository
    {
        // =========================
        // QUERY
        // =========================
        Task<List<Conversation>> GetUserConversationsAsync(Guid userId);
        Task<Conversation?> GetByIdAsync(Guid conversationId);
        Task<User?> GetUserByIdAsync(Guid userId);

        // =========================
        // COMMAND
        // =========================
        Task AddMessageAsync(Message message);

        // =========================
        // UNIT OF WORK
        // =========================
        Task SaveChangesAsync();
    }
}
