using Microsoft.AspNetCore.Mvc;
using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderRepository orders) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Order>> GetById(int id, CancellationToken cancellationToken) =>
        await orders.GetByIdAsync(id, cancellationToken) is { } order ? order : NotFound();

    [HttpPost]
    public async Task<ActionResult<Order>> Place(OrderInput input, CancellationToken cancellationToken)
    {
        var id = await orders.PlaceAsync(input, cancellationToken);
        var order = await orders.GetByIdAsync(id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, order);
    }
}
