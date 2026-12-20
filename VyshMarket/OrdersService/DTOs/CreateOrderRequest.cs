using System.ComponentModel.DataAnnotations;
namespace OrdersService.DTOs;

public class CreateOrderRequest {
    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal Amount { get; set; }
    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;
}