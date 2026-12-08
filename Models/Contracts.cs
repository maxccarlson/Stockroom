namespace InventoryApp.Models;

public sealed record ProductInput(string Sku, string Name, string? Description, int QuantityOnHand, int ReorderLevel, string Unit, string? Location);
public sealed record StockAdjustmentInput(int Change, string Reason);
public sealed record ProductResponse(int Id, string Sku, string Name, string? Description, int QuantityOnHand, int ReorderLevel, string Unit, string? Location, DateTime UpdatedAtUtc);
public sealed record MovementResponse(int Id, int Change, int QuantityAfter, string Reason, DateTime CreatedAtUtc);
