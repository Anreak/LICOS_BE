namespace licos_be.DTOs.Notification
{
    public class NotificationListResponse
    {
        public List<NotificationResponseDTO> Notifications { get; set; } = new();
        public string Message { get; set; } = string.Empty;
    }
}
