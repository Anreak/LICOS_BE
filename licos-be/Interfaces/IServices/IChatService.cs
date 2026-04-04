using licos_be.DTOs.Chat;

namespace licos_be.Interfaces.IServices
{
    public interface IChatService
    {
        // =========================
        // QUERY
        // =========================
        Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
        Task<List<MessageResponseDto>> GetMessagesAsync(Guid conversationId, Guid userId, int pageSize, DateTime? before);

        // =========================
        // COMMAND
        // =========================
        Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content);
    }
}
