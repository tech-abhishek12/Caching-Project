using System.ComponentModel.DataAnnotations;

namespace Store.Data.Models;

public sealed record Order(
    int Id,
    string CustomerName,
    decimal Total,
    DateTime CreatedAt,
    IReadOnlyList<OrderItem> Items);

public sealed record OrderItem(int ProductId, string ProductName, int Quantity, decimal UnitPrice);

/// <summary>The fields a client supplies when placing an order. Prices always come from the database.</summary>
public sealed record OrderInput(
    [Required, StringLength(200)] string CustomerName,
    [Required, MinLength(1), MaxLength(100)] IReadOnlyList<OrderItemInput> Items) : IValidatableObject
{
    // JSON such as {"items": [null]} gets past the attributes above, so it is checked here.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items.Any(item => item is null))
        {
            yield return new ValidationResult("Items cannot contain null.", [nameof(Items)]);
        }
    }
}

public sealed record OrderItemInput(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 1000)] int Quantity);
