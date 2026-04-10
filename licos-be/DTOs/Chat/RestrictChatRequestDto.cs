namespace licos_be.DTOs.Chat
{
    public class RestrictChatRequestDto
    {
        public Guid ConversationId { get; set; }
        public Guid TargetUserId { get; set; }
        public int DurationMinutes { get; set; }
    }
}
