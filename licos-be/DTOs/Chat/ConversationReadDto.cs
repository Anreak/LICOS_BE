namespace licos_be.DTOs.Chat
{
    public class ConversationReadDto
    {
        public Guid ConversationId { get; set; }
        public int UnreadCount { get; set; }
        public DateTime? LastReadAt { get; set; }
    }
}
