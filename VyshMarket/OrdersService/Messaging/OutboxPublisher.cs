using System.Text;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using RabbitMQ.Client;
using Shared.Messaging;
namespace OrdersService.Messaging;

public class OutboxPublisher : BackgroundService {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnection _rabbitMq;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(IServiceScopeFactory scopeFactory, RabbitMqConnection rabbitMq, ILogger<OutboxPublisher> logger) {
        _scopeFactory = scopeFactory;
        _rabbitMq = rabbitMq;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                using var channel = _rabbitMq.CreateChannel();
                channel.ConfirmSelect();
                while (!stoppingToken.IsCancellationRequested && channel.IsOpen) {
                    await PublishMessagesAsync(channel, stoppingToken);
                    await Task.Delay(1000, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                _logger.LogError(ex, "Failed to publish payment requests");

                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task PublishMessagesAsync(IModel channel, CancellationToken cancellationToken) {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var messages = await context.OutboxMessages.Where(x => x.ProcessedAt == null).OrderBy(x => x.CreatedAt).Take(50).ToListAsync(cancellationToken);
        foreach (var message in messages) {
            var body = Encoding.UTF8.GetBytes(message.Payload);
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = message.Id.ToString();
            properties.ContentType = "application/json";
            channel.BasicPublish(exchange: "", routingKey: RabbitMqConnection.PaymentRequestsQueue, mandatory: false, basicProperties: properties, body: body);
            channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
            message.ProcessedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}