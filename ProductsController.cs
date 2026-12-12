using ADODataService.Models;
using ADODataService.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Data;

namespace ADODataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private const string AllProductsCacheKey = "products:all";
    private readonly IProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

    public ProductsController(
        IProductRepository repository,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;

        int minutes = configuration.GetValue<int>("CacheSettings:ExpirationMinutes", 5);
        _cacheDuration = TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    // GET api/products
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!_cache.TryGetValue(AllProductsCacheKey, out List<Product>? products))
        {
            products = await _repository.GetAllProductsAsync();
            _cache.Set(AllProductsCacheKey, products, _cacheDuration);

            return Ok(new { message = "Products loaded from database and cached.", data = products });
        }

        return Ok(new { message = "Products loaded from memory cache.", data = products });
    }

    // GET api/products/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (id <= 0) return BadRequest(new { message = "ID must be greater than zero." });

        string key = $"products:{id}";
        if (!_cache.TryGetValue(key, out Product? product))
        {
            product = await _repository.GetProductByIdAsync(id);
            if (product is null) return NotFound(new { message = "Product not found." });

            _cache.Set(key, product, _cacheDuration);
        }

        return Ok(product);
    }

    // GET api/products/disconnected
    [HttpGet("disconnected")]
    public IActionResult GetDisconnected()
    {
        DataSet ds = _repository.GetProductsDataSet();
        DataTable table = ds.Tables["Products"]!;

        var rows = table.AsEnumerable().Select(row => new Product
        {
            ProductId = row.Field<int>("ProductId"),
            ProductName = row.Field<string>("ProductName") ?? "",
            Price = row.Field<decimal>("Price"),
            Quantity = row.Field<int>("Quantity")
        }).ToList();

        return Ok(new { message = "Data retrieved using SqlDataAdapter and DataSet.", data = rows });
    }

    // POST api/products
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Product product)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(product.ProductName))
            return BadRequest(new { message = "Product name is required." });

        int id = await _repository.AddProductAsync(product);
        ClearProductCache(id);

        return CreatedAtAction(nameof(GetById), new { id },
            new { message = "Product created successfully.", productId = id });
    }

    // PUT api/products/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] Product product)
    {
        if (id <= 0 || id != product.ProductId)
            return BadRequest(new { message = "Route ID and product ID must match." });

        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(product.ProductName))
            return BadRequest(new { message = "Product name is required." });

        bool updated = await _repository.UpdateProductAsync(product);
        if (!updated) return NotFound(new { message = "Product not found." });

        ClearProductCache(id);
        return Ok(new { message = "Product updated successfully." });
    }

    // DELETE api/products/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0) return BadRequest(new { message = "ID must be greater than zero." });

        try
        {
            bool deleted = await _repository.DeleteProductAsync(id);
            if (!deleted) return NotFound(new { message = "Product not found." });

            ClearProductCache(id);
            return Ok(new { message = "Product deleted successfully." });
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 547)
        {
            return Conflict(new { message = "This product is referenced by an order and cannot be deleted." });
        }
    }

    private void ClearProductCache(int id)
    {
        _cache.Remove(AllProductsCacheKey);
        _cache.Remove($"products:{id}");
    }
}
