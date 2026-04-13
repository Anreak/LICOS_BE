namespace licos_be.DTOs.Chat
{
    public class ParticipantDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public DateTime? ChatRestrictedUntil { get; set; }
        public bool IsOnline { get; set; }
    }
}
