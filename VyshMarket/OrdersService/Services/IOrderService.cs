using OrdersService.DTOs;
using OrdersService.Models;
namespace OrdersService.Services;

public interface IOrderService {
    Task<Order> CreateOrderAsync(Guid userId, CreateOrderRequest request);
    Task<List<Order>> GetOrdersAsync(Guid userId);
    Task<Order?> GetOrderAsync(Guid userId, Guid orderId);
}