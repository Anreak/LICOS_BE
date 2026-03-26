namespace licos_be.DTOs.Notification
{
    public class NotificationResponseDTO
    {
        public string Content { get; set; } = null!;
        public string? Type { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public Guid NotificationId { get; set; }
    }
}
