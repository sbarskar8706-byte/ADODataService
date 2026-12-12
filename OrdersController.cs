using ADODataService.Models;
using ADODataService.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace ADODataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IProductRepository _repository;
    private readonly IMemoryCache _cache;

    public OrdersController(IProductRepository repository, IMemoryCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    // POST api/orders
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] OrderRequest request)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            return BadRequest(new { message = "Customer name is required." });
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(new { message = "At least one order item is required." });
        if (request.Items.GroupBy(x => x.ProductId).Any(group => group.Count() > 1))
            return BadRequest(new { message = "Each product can appear only once in an order." });

        try
        {
            int orderId = await _repository.CreateOrderAsync(request);

            _cache.Remove("products:all");
            foreach (var item in request.Items.DistinctBy(x => x.ProductId))
                _cache.Remove($"products:{item.ProductId}");

            return Ok(new { message = "Order created successfully.", orderId });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
