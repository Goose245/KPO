using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using RabbitMQ.Client;
using Shared.Events;
using Shared.Messaging;
namespace PaymentsService.Messaging;

public class PaymentRequestConsumer : BackgroundService {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnection _rabbitMq;
    private readonly ILogger<PaymentRequestConsumer> _logger;
    public PaymentRequestConsumer(IServiceScopeFactory scopeFactory, RabbitMqConnection rabbitMq, ILogger<PaymentRequestConsumer> logger) {
        _scopeFactory = scopeFactory;
        _rabbitMq = rabbitMq;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                using var channel = _rabbitMq.CreateChannel();
                while (!stoppingToken.IsCancellationRequested && channel.IsOpen) {
                    var message = channel.BasicGet(RabbitMqConnection.PaymentRequestsQueue, autoAck: false);
                    if (message == null) {
                        await Task.Delay(500, stoppingToken);
                        continue;
                    }
                    try {
                        var payload = Encoding.UTF8.GetString(message.Body.ToArray());
                        var paymentRequest =JsonSerializer.Deserialize<PaymentRequestEvent>(payload);
                        if (paymentRequest == null || paymentRequest.MessageId == Guid.Empty || paymentRequest.OrderId == Guid.Empty || paymentRequest.UserId == Guid.Empty) {
                            channel.BasicReject(message.DeliveryTag, false);
                            continue;
                        }

                        await SaveMessageAsync(paymentRequest, payload, stoppingToken);
                        channel.BasicAck(message.DeliveryTag, false);
                    }
                    catch (JsonException ex) {
                        _logger.LogError(ex, "Invalid payment request");
                        channel.BasicReject(message.DeliveryTag, false);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                        _logger.LogError(ex, "Failed to save payment request");
                        channel.BasicNack(message.DeliveryTag, false, true);
                        await Task.Delay(2000, stoppingToken);
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                _logger.LogError(ex, "RabbitMQ connection error");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task SaveMessageAsync(PaymentRequestEvent paymentRequest, string payload, CancellationToken cancellationToken) {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "InboxMessages"
                ("Id", "OrderId", "Payload", "ReceivedAt")
            VALUES
                ({paymentRequest.MessageId},
                 {paymentRequest.OrderId},
                 {payload},
                 {DateTime.UtcNow})
            ON CONFLICT DO NOTHING
            """,
            cancellationToken
        );
    }
}