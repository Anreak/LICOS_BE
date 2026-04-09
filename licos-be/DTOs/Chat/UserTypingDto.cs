namespace licos_be.DTOs.Chat
{
    public class UserTypingDto
    {
        public Guid ConversationId { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public bool IsTyping { get; set; }
    }
}
