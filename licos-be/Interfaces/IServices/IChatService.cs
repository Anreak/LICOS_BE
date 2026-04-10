using licos_be.DTOs.Chat;

namespace licos_be.Interfaces.IServices
{
    public interface IChatService
    {
        // =========================
        // Query
        // =========================
        Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
        Task<List<MessageResponseDto>> GetMessagesAsync(Guid conversationId, Guid userId, int pageSize, DateTime? before);

        //UC-23
        Task<Guid> GetOrCreatePrivateChatAsync(Guid competitionId, Guid memberId);

        Task<List<ParticipantDto>> GetParticipantsAsync(Guid conversationId, Guid userId);
        Task<object> GetMyStatusAsync(Guid conversationId, Guid userId);
        // =========================
        // Command
        // =========================
        Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content);

        Task RemoveUserFromCompetitionChatAsync(Guid competitionId, Guid userId);
        // UC-54
        Task AutoJoinCompetitionChatAsync(Guid competitionId, Guid userId);
        Task AutoJoinTeamAsync(Guid competitionId, List<Guid> teamMemberIds);

        // =========================
        // Read / Unread 
        // =========================
        Task<ConversationReadDto> MarkAsReadAsync(Guid conversationId, Guid userId);

        // =========================
        // Edit / Delete Message
        // =========================
        Task<MessageResponseDto> EditMessageAsync(Guid messageId, Guid userId, string content);
        Task DeleteMessageAsync(Guid messageId, Guid userId);

        // =========================
        // UC-50: Moderator Group - Restrict Chat
        // =========================
        Task RestrictChatAsync(Guid conversationId, Guid organizerId, Guid targetUserId, int durationMinutes);
        Task UnrestrictChatAsync(Guid conversationId, Guid organizerId, Guid targetUserId);

        // =========================
        // Others 
        // =========================    
        Task LeaveConversationAsync(Guid conversationId, Guid userId);
        Task KickMemberAsync(Guid conversationId, Guid organizerId, Guid targetUserId);
    }
}
