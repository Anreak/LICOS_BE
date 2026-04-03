namespace licos_be.DTOs.Appeal;

public class AppealEventResponseDto
{
    public Guid AppealEventId { get; set; }
    public string EventTypeCode { get; set; } = null!;
    public DateTime EventAt { get; set; }
    public string? EventNote { get; set; }
    public Guid? EventByUserId { get; set; }
    public string? EventByUserName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}
