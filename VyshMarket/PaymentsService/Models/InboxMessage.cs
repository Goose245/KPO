namespace PaymentsService.Models;
public class InboxMessage {
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}