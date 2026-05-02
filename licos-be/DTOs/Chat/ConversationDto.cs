namespace licos_be.DTOs.Chat
{
    public class ConversationDto
    {
        public Guid ConversationId { get; set; }
        public string? Title { get; set; }
        public string? TitleDisplayName { get; set; }
        public string? LastMessage { get; set; }
        public DateTime? LastMessageTime { get; set; }
        public string? LastSenderName { get; set; }
        public int UnreadCount { get; set; }
    }
}
