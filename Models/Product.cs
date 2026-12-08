using System.ComponentModel.DataAnnotations;

namespace InventoryApp.Models;

public sealed class Product
{
    public int Id { get; set; }
    [MaxLength(40)] public required string Sku { get; set; }
    [MaxLength(120)] public required string Name { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public int QuantityOnHand { get; set; }
    public int ReorderLevel { get; set; }
    [MaxLength(20)] public required string Unit { get; set; }
    [MaxLength(80)] public string? Location { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public List<StockMovement> Movements { get; set; } = [];
}
