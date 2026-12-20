namespace Shared.Events;

public class PaymentResultEvent {
    public Guid MessageId { get; set; }
    public Guid OrderId { get; set; }
    public bool IsSuccessful { get; set; }
}