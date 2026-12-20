using System.ComponentModel.DataAnnotations;

namespace OrdersService.Api.Dtos;

public sealed class CreateOrderRequest
{
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335",
        ErrorMessage = "amount must be positive")]
    [RegularExpression(@"^\d+(\.\d{1,2})?$",
        ErrorMessage = "amount must have at most 2 decimal places")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(1024, MinimumLength = 1)]
    public string Description { get; set; } = default!;
}