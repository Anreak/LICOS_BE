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
        Task<Conversation?> GetPrivateChatAsync(Guid competitionId, Guid memberId, Guid organizerId);
        Task<Conversation?> GetCompetitionGroupChatAsync(Guid competitionId);

        // =========================
        // COMMAND
        // =========================
        Task AddMessageAsync(Message message);      
        Task AddConversationAsync(Conversation conversation);
        Task AddConversationParticipantAsync(ConversationParticipant participant);

        // =========================
        // UNIT OF WORK
        // =========================
        Task SaveChangesAsync();
    }
}
