using Microsoft.AspNetCore.Mvc;
using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Api.Controllers;

[ApiController]
[Route("api/catalog")]
public sealed class CatalogController(IProductRepository products) : ControllerBase
{
    /// <summary>Read-heavy endpoint: categories with nested products, from the DataSet and then the cache.</summary>
    [HttpGet]
    public IReadOnlyList<CatalogCategory> Get() => products.GetCatalog();
}
