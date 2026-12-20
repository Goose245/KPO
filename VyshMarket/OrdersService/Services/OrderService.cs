using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.DTOs;
using OrdersService.Models;
using Shared.Events;
namespace OrdersService.Services;

public class OrderService : IOrderService {
    private readonly OrdersDbContext _context;
    public OrderService(OrdersDbContext context) {
        _context = context;
    }
    public async Task<Order> CreateOrderAsync( Guid userId, CreateOrderRequest request) {
        var order = new Order {
            Id = Guid.NewGuid(),
            UserId = userId,
            Amount = request.Amount,
            Description = request.Description,
            Status = OrderStatus.NEW,
            CreatedAt = DateTime.UtcNow
        };
        var paymentEvent = new PaymentRequestEvent {
            MessageId = Guid.NewGuid(),
            OrderId = order.Id,
            UserId = order.UserId,
            Amount = order.Amount
        };
        var outboxMessage = new OutboxMessage {
            Id = paymentEvent.MessageId,
            Payload = JsonSerializer.Serialize(paymentEvent),
            CreatedAt = DateTime.UtcNow
        };
        _context.Orders.Add(order);
        _context.OutboxMessages.Add(outboxMessage);
        await _context.SaveChangesAsync();

        return order;
    }

    public async Task<List<Order>> GetOrdersAsync(Guid userId) {
        return await _context.Orders.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync();
    }

    public async Task<Order?> GetOrderAsync(Guid userId, Guid orderId) {
        return await _context.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId);
    }
}