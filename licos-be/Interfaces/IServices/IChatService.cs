using licos_be.DTOs.Chat;

namespace licos_be.Interfaces.IServices
{
    public interface IChatService
    {
        Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
        Task<List<MessageResponseDto>> GetMessagesAsync(Guid conversationId, Guid userId, int pageSize, DateTime? before);
        Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content);
    }
}
