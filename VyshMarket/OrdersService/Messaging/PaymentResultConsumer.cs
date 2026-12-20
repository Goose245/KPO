using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.Models;
using RabbitMQ.Client;
using Shared.Events;
using Shared.Messaging;
namespace OrdersService.Messaging;

public class PaymentResultConsumer : BackgroundService {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnection _rabbitMq;
    private readonly ILogger<PaymentResultConsumer> _logger;

    public PaymentResultConsumer(IServiceScopeFactory scopeFactory, RabbitMqConnection rabbitMq, ILogger<PaymentResultConsumer> logger) {
        _scopeFactory = scopeFactory;
        _rabbitMq = rabbitMq;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                using var channel = _rabbitMq.CreateChannel();
                while (!stoppingToken.IsCancellationRequested && channel.IsOpen) {
                    var message = channel.BasicGet(RabbitMqConnection.PaymentResultsQueue,autoAck: false);
                    if (message == null) {
                        await Task.Delay(500, stoppingToken);
                        continue;
                    }
                    try {
                        var paymentResult = JsonSerializer.Deserialize<PaymentResultEvent>(message.Body.ToArray());
                        if (paymentResult == null || paymentResult.OrderId == Guid.Empty) {
                            channel.BasicReject(message.DeliveryTag, false);
                            continue;
                        }
                        await UpdateOrderStatusAsync(
                            paymentResult,
                            stoppingToken
                        );
                        channel.BasicAck(message.DeliveryTag, false);
                    }
                    catch (JsonException ex) {
                        _logger.LogError(ex, "Invalid payment result");
                        channel.BasicReject(message.DeliveryTag, false);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                        _logger.LogError(ex, "Failed to process payment result");
                        channel.BasicNack(message.DeliveryTag,false,true);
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

    private async Task UpdateOrderStatusAsync(PaymentResultEvent paymentResult, CancellationToken cancellationToken) {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var status = paymentResult.IsSuccessful ? OrderStatus.FINISHED : OrderStatus.CANCELLED;
        await context.Orders.Where(x => x.Id == paymentResult.OrderId && x.Status == OrderStatus.NEW).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, status),cancellationToken);
    }
}