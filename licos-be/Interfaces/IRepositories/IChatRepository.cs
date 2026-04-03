using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IChatRepository
    {
        Task<List<Conversation>> GetUserConversationsAsync(Guid userId);
        Task<Conversation?> GetByIdAsync(Guid conversationId);
        Task<User?> GetUserByIdAsync(Guid userId);
        Task AddMessageAsync(Message message);
        Task SaveChangesAsync();
    }
}
