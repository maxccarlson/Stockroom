using InventoryApp.Data;
using InventoryApp.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Inventory")
    ?? throw new InvalidOperationException("Connection string 'Inventory' is not configured.");

builder.Services.AddDbContext<InventoryDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

// EnsureCreated keeps this demo runnable without a migration step. Replace with EF migrations in production.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.EnsureCreatedAsync();
}

var api = app.MapGroup("/api");

api.MapGet("/products", async (InventoryDbContext db, string? search, bool? lowStock, CancellationToken ct) =>
{
    var query = db.Products.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim();
        query = query.Where(p => p.Sku.Contains(term) || p.Name.Contains(term) || (p.Location != null && p.Location.Contains(term)));
    }
    if (lowStock == true) query = query.Where(p => p.QuantityOnHand <= p.ReorderLevel);
    var products = await query.OrderBy(p => p.Name).Select(p => new ProductResponse(
        p.Id, p.Sku, p.Name, p.Description, p.QuantityOnHand, p.ReorderLevel, p.Unit, p.Location, p.UpdatedAtUtc)).ToListAsync(ct);
    return Results.Ok(products);
});

api.MapGet("/products/{id:int}", async (int id, InventoryDbContext db, CancellationToken ct) =>
{
    var product = await db.Products.AsNoTracking().Where(p => p.Id == id)
        .Select(p => new ProductResponse(p.Id, p.Sku, p.Name, p.Description, p.QuantityOnHand, p.ReorderLevel, p.Unit, p.Location, p.UpdatedAtUtc))
        .FirstOrDefaultAsync(ct);
    return product is null ? Results.NotFound() : Results.Ok(product);
});

api.MapPost("/products", async (ProductInput input, InventoryDbContext db, CancellationToken ct) =>
{
    var errors = Validate(input);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var sku = input.Sku.Trim();
    if (await db.Products.AnyAsync(p => p.Sku == sku, ct))
        return Results.Conflict(new { message = "A product with this SKU already exists." });

    var now = DateTime.UtcNow;
    var product = new Product
    {
        Sku = sku, Name = input.Name.Trim(), Description = Clean(input.Description), Unit = input.Unit.Trim(),
        Location = Clean(input.Location), ReorderLevel = input.ReorderLevel, QuantityOnHand = input.QuantityOnHand,
        CreatedAtUtc = now, UpdatedAtUtc = now
    };
    db.Products.Add(product);
    if (product.QuantityOnHand > 0)
        db.StockMovements.Add(new StockMovement { Product = product, Change = product.QuantityOnHand, QuantityAfter = product.QuantityOnHand, Reason = "Initial stock", CreatedAtUtc = now });
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/products/{product.Id}", ToResponse(product));
});

api.MapPut("/products/{id:int}", async (int id, ProductInput input, InventoryDbContext db, CancellationToken ct) =>
{
    var errors = Validate(input, includeQuantity: false);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var product = await db.Products.FindAsync([id], ct);
    if (product is null) return Results.NotFound();
    var sku = input.Sku.Trim();
    if (await db.Products.AnyAsync(p => p.Id != id && p.Sku == sku, ct))
        return Results.Conflict(new { message = "A product with this SKU already exists." });
    product.Sku = sku; product.Name = input.Name.Trim(); product.Description = Clean(input.Description);
    product.Unit = input.Unit.Trim(); product.Location = Clean(input.Location); product.ReorderLevel = input.ReorderLevel;
    product.UpdatedAtUtc = DateTime.UtcNow;
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict(new { message = "This product changed while you were editing it. Reload and try again." }); }
    return Results.Ok(ToResponse(product));
});

api.MapDelete("/products/{id:int}", async (int id, InventoryDbContext db, CancellationToken ct) =>
{
    var product = await db.Products.FindAsync([id], ct);
    if (product is null) return Results.NotFound();
    if (await db.StockMovements.AnyAsync(m => m.ProductId == id, ct))
        return Results.Conflict(new { message = "Products with stock history cannot be deleted. Set quantity to zero and mark the item inactive in a production version." });
    db.Products.Remove(product);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
});

api.MapPost("/products/{id:int}/adjustments", async (int id, StockAdjustmentInput input, InventoryDbContext db, CancellationToken ct) =>
{
    if (input.Change == 0 || string.IsNullOrWhiteSpace(input.Reason))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["adjustment"] = ["Change must be non-zero and reason is required."] });
    var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
    if (product is null) return Results.NotFound();
    var resultingQuantity = product.QuantityOnHand + input.Change;
    if (resultingQuantity < 0)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["change"] = ["Adjustment cannot reduce stock below zero."] });
    var now = DateTime.UtcNow;
    product.QuantityOnHand = resultingQuantity;
    product.UpdatedAtUtc = now;
    db.StockMovements.Add(new StockMovement { ProductId = product.Id, Change = input.Change, QuantityAfter = resultingQuantity, Reason = input.Reason.Trim(), CreatedAtUtc = now });
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict(new { message = "Stock changed at the same time. Refresh the item and retry the adjustment." }); }
    return Results.Ok(ToResponse(product));
});

api.MapGet("/products/{id:int}/movements", async (int id, InventoryDbContext db, CancellationToken ct) =>
{
    if (!await db.Products.AnyAsync(p => p.Id == id, ct)) return Results.NotFound();
    var movements = await db.StockMovements.AsNoTracking().Where(m => m.ProductId == id)
        .OrderByDescending(m => m.CreatedAtUtc)
        .Select(m => new MovementResponse(m.Id, m.Change, m.QuantityAfter, m.Reason, m.CreatedAtUtc)).ToListAsync(ct);
    return Results.Ok(movements);
});

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.Run();

static ProductResponse ToResponse(Product p) => new(p.Id, p.Sku, p.Name, p.Description, p.QuantityOnHand, p.ReorderLevel, p.Unit, p.Location, p.UpdatedAtUtc);
static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
static Dictionary<string, string[]> Validate(ProductInput input, bool includeQuantity = true)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(input.Sku) || input.Sku.Length > 40) errors["sku"] = ["SKU is required and must be 40 characters or fewer."];
    if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 120) errors["name"] = ["Name is required and must be 120 characters or fewer."];
    if (string.IsNullOrWhiteSpace(input.Unit) || input.Unit.Length > 20) errors["unit"] = ["Unit is required and must be 20 characters or fewer."];
    if (input.ReorderLevel < 0) errors["reorderLevel"] = ["Reorder level cannot be negative."];
    if (includeQuantity && input.QuantityOnHand < 0) errors["quantityOnHand"] = ["Quantity cannot be negative."];
    return errors;
}
