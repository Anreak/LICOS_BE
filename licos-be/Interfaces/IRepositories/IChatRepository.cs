using licos_be.DTOs.Chat;
using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IChatRepository
    {
        // =========================
        // QUERY
        // =========================
        Task<List<ConversationDto>> GetUserConversationsAsync(Guid userId);
        Task<Conversation?> GetByIdAsync(Guid conversationId);
        Task<User?> GetUserByIdAsync(Guid userId);
        Task<Conversation?> GetPrivateChatAsync(Guid competitionId, Guid memberId, Guid organizerId);
        Task<Conversation?> GetCompetitionGroupChatAsync(Guid competitionId);
        Task<Message?> GetMessageByIdAsync(Guid messageId);
        // =========================
        // COMMAND
        // =========================
        Task AddMessageAsync(Message message);      
        Task AddConversationAsync(Conversation conversation);
        Task AddConversationParticipantAsync(ConversationParticipant participant);

        // =========================
        // READ / UNREAD
        // =========================
        Task<ConversationParticipant?> GetParticipantAsync(Guid conversationId, Guid userId);
        Task<int> CountUnreadMessagesAsync(Guid conversationId, DateTime? lastReadAt);
        Task UpsertLastReadAsync(Guid conversationId, Guid userId, DateTime readAt);

        // =========================
        // UNIT OF WORK
        // =========================
        Task SaveChangesAsync();

    }
}
