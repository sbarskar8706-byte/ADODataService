using System.ComponentModel.DataAnnotations;

namespace ADODataService.Models;

public class OrderRequest
{
    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<OrderItemRequest> Items { get; set; } = new();
}
