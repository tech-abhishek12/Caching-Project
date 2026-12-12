using System.ComponentModel.DataAnnotations;

namespace Store.Data.Models;

public sealed record Product(int Id, int CategoryId, string CategoryName, string Name, decimal Price, int Stock);

/// <summary>The fields a client supplies when creating or updating a product.</summary>
public sealed record ProductInput(
    [Range(1, int.MaxValue)] int CategoryId,
    [Required, StringLength(200)] string Name,
    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true)] decimal Price,
    [Range(0, int.MaxValue)] int Stock);
