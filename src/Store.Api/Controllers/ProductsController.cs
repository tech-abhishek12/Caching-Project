using Microsoft.AspNetCore.Mvc;
using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductRepository products) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<Product>> GetAll(CancellationToken cancellationToken) =>
        await products.GetAllAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id, CancellationToken cancellationToken) =>
        await products.GetByIdAsync(id, cancellationToken) is { } product ? product : NotFound();

    [HttpPost]
    public async Task<ActionResult<Product>> Create(ProductInput input, CancellationToken cancellationToken)
    {
        var id = await products.CreateAsync(input, cancellationToken);
        var product = await products.GetByIdAsync(id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductInput input, CancellationToken cancellationToken) =>
        await products.UpdateAsync(id, input, cancellationToken) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await products.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
