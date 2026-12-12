using ADODataService.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace ADODataService.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");
    }

    // Connected model: SqlConnection + SqlCommand + SqlDataReader.
    public async Task<List<Product>> GetAllProductsAsync()
    {
        var products = new List<Product>();

        await using var con = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(
            @"SELECT ProductId, ProductName, Price, Quantity
              FROM dbo.Products ORDER BY ProductId;", con);

        await con.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
            products.Add(MapProduct(reader));

        return products;
    }

    public async Task<Product?> GetProductByIdAsync(int id)
    {
        await using var con = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(
            @"SELECT ProductId, ProductName, Price, Quantity
              FROM dbo.Products WHERE ProductId = @ProductId;", con);

        cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await con.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapProduct(reader) : null;
    }

    public async Task<int> AddProductAsync(Product product)
    {
        const string sql = @"
            INSERT INTO dbo.Products (ProductName, Price, Quantity)
            OUTPUT INSERTED.ProductId
            VALUES (@ProductName, @Price, @Quantity);";

        await using var con = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, con);

        AddProductParameters(cmd, product);
        await con.OpenAsync();

        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateProductAsync(Product product)
    {
        const string sql = @"
            UPDATE dbo.Products
            SET ProductName = @ProductName,
                Price = @Price,
                Quantity = @Quantity
            WHERE ProductId = @ProductId;";

        await using var con = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, con);

        cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
        AddProductParameters(cmd, product);

        await con.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteProductAsync(int id)
    {
        await using var con = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(
            "DELETE FROM dbo.Products WHERE ProductId = @ProductId;", con);

        cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await con.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // Disconnected model: SqlDataAdapter fills a DataSet.
    public DataSet GetProductsDataSet()
    {
        var dataSet = new DataSet();

        using var con = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(
            @"SELECT ProductId, ProductName, Price, Quantity
              FROM dbo.Products ORDER BY ProductId;", con);

        adapter.Fill(dataSet, "Products");
        return dataSet;
    }

    // Transaction: order, stock updates and order-item rows are atomic.
    public async Task<int> CreateOrderAsync(OrderRequest request)
    {
        await using var con = new SqlConnection(_connectionString);
        await con.OpenAsync();

        using var transaction = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            int orderId;

            await using (var orderCmd = new SqlCommand(
                @"INSERT INTO dbo.Orders (CustomerName)
                  OUTPUT INSERTED.OrderId VALUES (@CustomerName);",
                con, transaction))
            {
                orderCmd.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 100)
                    .Value = request.CustomerName.Trim();

                orderId = Convert.ToInt32(await orderCmd.ExecuteScalarAsync());
            }

            foreach (var item in request.Items)
            {
                await using (var stockCmd = new SqlCommand(
                    @"UPDATE dbo.Products
                      SET Quantity = Quantity - @Quantity
                      WHERE ProductId = @ProductId AND Quantity >= @Quantity;",
                    con, transaction))
                {
                    stockCmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                    stockCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;

                    int rows = await stockCmd.ExecuteNonQueryAsync();
                    if (rows != 1)
                        throw new InvalidOperationException(
                            $"Product {item.ProductId} does not exist or has insufficient stock.");
                }

                await using var itemCmd = new SqlCommand(
                    @"INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity)
                      VALUES (@OrderId, @ProductId, @Quantity);",
                    con, transaction);

                itemCmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                itemCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                itemCmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;

                await itemCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return orderId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static Product MapProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
        ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
        Price = reader.GetDecimal(reader.GetOrdinal("Price")),
        Quantity = reader.GetInt32(reader.GetOrdinal("Quantity"))
    };

    private static void AddProductParameters(SqlCommand cmd, Product product)
    {
        cmd.Parameters.Add("@ProductName", SqlDbType.NVarChar, 100)
            .Value = product.ProductName.Trim();

        var price = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = product.Price;

        cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = product.Quantity;
    }
}
