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

        //UC-23
        Task<Guid> GetOrCreatePrivateChatAsync(Guid competitionId, Guid memberId);

        // =========================
        // COMMAND
        // =========================
        Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content);

        Task RemoveUserFromCompetitionChatAsync(Guid competitionId, Guid userId);
        // UC-54
        Task AutoJoinCompetitionChatAsync(Guid competitionId, Guid userId);
        Task AutoJoinTeamAsync(Guid competitionId, List<Guid> teamMemberIds);

        // =========================
        // READ / UNREAD
        // =========================
        Task<ConversationReadDto> MarkAsReadAsync(Guid conversationId, Guid userId);

        // =========================
        // EDIT / DELETE
        // =========================
        Task<MessageResponseDto> EditMessageAsync(Guid messageId, Guid userId, string content);
        Task DeleteMessageAsync(Guid messageId, Guid userId);
    }
}
