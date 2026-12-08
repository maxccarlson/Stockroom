using System.ComponentModel.DataAnnotations;

namespace InventoryApp.Models;

public sealed class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Change { get; set; }
    public int QuantityAfter { get; set; }
    [MaxLength(200)] public required string Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
