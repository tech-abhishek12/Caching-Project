namespace Store.Data.Models;

public sealed record CatalogCategory(int Id, string Name, IReadOnlyList<CatalogProduct> Products);

public sealed record CatalogProduct(int Id, string Name, decimal Price, bool InStock);
