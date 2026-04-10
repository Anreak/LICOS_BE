namespace licos_be.DTOs.Chat
{
    public class MessageResponseDto
    {
        public Guid MessageId { get; set; }
        public Guid ConversationId { get; set; }
        public Guid SenderUserId { get; set; }
        public string? SenderName { get; set; }   
        public string? SenderAvatar { get; set; }
        public string? Body { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? EditedAt { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsRead { get; set; }
    }
}
