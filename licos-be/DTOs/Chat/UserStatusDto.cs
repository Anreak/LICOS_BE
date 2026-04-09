namespace licos_be.DTOs.Chat
{
    public class UserStatusDto
    {
        public Guid UserId { get; set; }
        public bool IsOnline { get; set; }
    }
}
