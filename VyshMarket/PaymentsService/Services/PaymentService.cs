using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using PaymentsService.Models;
using Shared.Events;
namespace PaymentsService.Services;

public class PaymentService {
    private readonly PaymentsDbContext _context;
    public PaymentService(PaymentsDbContext context) {
        _context = context;
    }
    public async Task ProcessPaymentAsync(Guid messageId, CancellationToken cancellationToken) {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var message = await _context.InboxMessages.FromSqlInterpolated(
                $"""
                SELECT * FROM "InboxMessages"
                WHERE "Id" = {messageId}
                AND "ProcessedAt" IS NULL
                FOR UPDATE SKIP LOCKED
                """
            ).AsTracking().ToListAsync(cancellationToken);
        var inboxMessage = message.FirstOrDefault();
        if (inboxMessage == null) {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }
        var paymentRequest = JsonSerializer.Deserialize<PaymentRequestEvent>(inboxMessage.Payload);
        if (paymentRequest == null) {
            throw new InvalidOperationException("Invalid payment request");
        }
        var isSuccessful = false;
        if (paymentRequest.Amount > 0 && paymentRequest.Amount <= 1000000000m && decimal.Round(paymentRequest.Amount, 2) == paymentRequest.Amount) {
            var updatedRows = await _context.Accounts.Where(x => x.UserId == paymentRequest.UserId && x.Balance >= paymentRequest.Amount).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Balance, x => x.Balance - paymentRequest.Amount), cancellationToken);
            isSuccessful = updatedRows == 1;
        }
        var paymentResult = new PaymentResultEvent {MessageId = Guid.NewGuid(), OrderId = paymentRequest.OrderId, IsSuccessful = isSuccessful};
        var outboxMessage = new OutboxMessage {Id = paymentResult.MessageId, Payload = JsonSerializer.Serialize(paymentResult), CreatedAt = DateTime.UtcNow};
        inboxMessage.ProcessedAt = DateTime.UtcNow;
        _context.OutboxMessages.Add(outboxMessage);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}