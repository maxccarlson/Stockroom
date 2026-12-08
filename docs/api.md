# REST API reference

All endpoints use JSON. Product quantities are integer counts in the item's selected unit. Validation errors use `application/problem+json` when emitted by ASP.NET Core; business conflicts include a `message` property.

## Products

### `GET /api/products`

Returns products ordered by name.

| Query | Optional | Effect |
|---|---|---|
| `search` | yes | Matches SKU, name, or location |
| `lowStock=true` | yes | Restricts results to quantity on hand less than or equal to reorder level |

### `GET /api/products/{id}`

Returns one item or `404`.

### `POST /api/products`

Creates an item and, when starting quantity is greater than zero, records an `Initial stock` movement.

```json
{
  "sku": "HW-008",
  "name": "Hex bolt M8",
  "description": "Stainless steel",
  "quantityOnHand": 24,
  "reorderLevel": 8,
  "unit": "each",
  "location": "Aisle 2 / Bin 4"
}
```

Returns `201 Created`, `400` for invalid values, or `409 Conflict` for a duplicate SKU.

### `PUT /api/products/{id}`

Updates descriptive fields and reorder level. The current quantity is deliberately excluded; use an adjustment to change stock. Returns `200`, `404`, or `409` for a duplicate SKU or concurrency conflict.

### `DELETE /api/products/{id}`

Deletes an item only when it has no stock movement history. Returns `204`, `404`, or `409` when history exists.

## Stock adjustments and history

### `POST /api/products/{id}/adjustments`

Applies a signed, non-zero quantity change and requires a reason. The resulting quantity cannot be negative.

```json
{ "change": -3, "reason": "Used for work order 1042" }
```

Returns the updated product, `400` for an invalid adjustment, `404` for an unknown item, or `409` for a concurrent stock change.

### `GET /api/products/{id}/movements`

Returns the item's movement history, newest first. Each movement includes `change`, `quantityAfter`, `reason`, and `createdAtUtc`.

## Health

### `GET /api/health`

Returns `{ "status": "ok" }` while the web process is responding. This endpoint does not check SQL Server availability.
