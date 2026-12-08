# Architecture and data model

## Shape of the app

The ASP.NET Core application serves the static browser UI from `wwwroot` and exposes same-origin REST endpoints under `/api`. Minimal API route handlers validate requests, call `InventoryDbContext`, and return JSON or standard HTTP status codes. Entity Framework Core maps the C# entities to SQL Server tables.

```text
Browser (HTML / CSS / JavaScript)
           │ fetch /api/*
           ▼
ASP.NET Core minimal API ─── EF Core ─── SQL Server
```

Keeping the UI and API on the same origin avoids a separate CORS configuration for this small prototype. The API boundary also gives a future ERP integration or another client a place to connect.

## Data model

### Product

| Field | Purpose |
|---|---|
| `Id` | Database identity |
| `Sku` | Unique item identifier, indexed as unique |
| `Name`, `Description` | Human-readable item information |
| `QuantityOnHand` | Current whole-number balance |
| `ReorderLevel` | Threshold used for the low stock view |
| `Unit`, `Location` | Inventory context |
| `CreatedAtUtc`, `UpdatedAtUtc` | UTC timestamps |
| `RowVersion` | SQL Server rowversion used for optimistic concurrency |

### StockMovement

Each movement belongs to a product and records a signed `Change`, the resulting `QuantityAfter`, a required `Reason`, and a UTC timestamp. The product plus timestamp index supports loading an item's history. The restrictive foreign key prevents deleting an item with recorded history.

The API updates the product balance and inserts its movement in one EF Core `SaveChanges` operation. SQL Server commits both together. The rowversion detects competing updates so the API can return a conflict instead of silently overwriting a concurrently changed item.

## Persistence setup

For a quick local demo, startup calls `EnsureCreatedAsync()`. It creates a database and schema from the EF Core model when the database does not exist. `EnsureCreated` does not update an existing schema and is not a substitute for migrations. For a maintained application, add EF Core migrations, apply them through a controlled deployment step, and remove startup schema creation.

The connection string is read from `ConnectionStrings:Inventory`, with a LocalDB default in `appsettings.json`. Override it through normal .NET configuration for other SQL Server environments. Credentials should come from a managed secret store or environment configuration, not source control.

## Security and operational follow-up

This is a prototype with no authentication or authorization. Before exposing it to employees, add the organization's identity provider and role checks, identify the actor for each stock movement, validate deployment-specific database permissions, and use managed secrets and HTTPS. Add structured logs, health checks that verify database connectivity, backups, and a migration/deployment process. Add request rate/size limits and security headers according to the hosting environment.

The current health endpoint (`GET /api/health`) reports process availability only; it does not verify the database.
