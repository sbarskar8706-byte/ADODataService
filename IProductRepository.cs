using ADODataService.Models;
using System.Data;

namespace ADODataService.Repositories;

public interface IProductRepository
{
    Task<List<Product>> GetAllProductsAsync();
    Task<Product?> GetProductByIdAsync(int id);
    Task<int> AddProductAsync(Product product);
    Task<bool> UpdateProductAsync(Product product);
    Task<bool> DeleteProductAsync(int id);
    DataSet GetProductsDataSet();
    Task<int> CreateOrderAsync(OrderRequest request);
}
