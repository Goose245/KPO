using Microsoft.AspNetCore.Mvc;
using OrdersService.DTOs;
using OrdersService.Services;
namespace OrdersService.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase {
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService) {
        _orderService = orderService;
    }
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromHeader(Name = "X-User-Id")] Guid userId, [FromBody] CreateOrderRequest request) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        if (decimal.Round(request.Amount, 2) != request.Amount) {
            return BadRequest("Amount must have at most two decimal places");
        }
        var order = await _orderService.CreateOrderAsync(userId, request);

        return AcceptedAtAction(nameof(GetOrderStatus), new { orderId = order.Id }, order);
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromHeader(Name = "X-User-Id")] Guid userId) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        var orders = await _orderService.GetOrdersAsync(userId);

        return Ok(orders);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> GetOrderStatus([FromHeader(Name = "X-User-Id")] Guid userId, Guid orderId) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        var order = await _orderService.GetOrderAsync(userId, orderId);
        if (order == null) {
            return NotFound("Order not found");
        }
        return Ok(new {order.Id, order.Status});
    }
}