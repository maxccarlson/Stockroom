# Business workflow and assumptions

## Problem this prototype addresses

Teams often track parts in spreadsheets or rely on memory. That makes it hard to find an item, spot low stock, or explain why the count changed. Stockroom makes the current count visible and keeps a simple record of every count change.

## Main workflow

1. Add an item with a unique SKU, name, unit, storage location, starting quantity, and reorder level.
2. Search for an item by name, SKU, or location, or filter the list to items at or below their reorder level.
3. Record a receipt, usage, or count correction as a signed quantity change. A reason is required.
4. Review the item history to see each change, its reason, timestamp, and resulting balance.

Starting stock is recorded as the first movement. Later edits change descriptive fields and the reorder level; changing stock goes through an adjustment so the balance has a corresponding history entry.

## Prototype assumptions

- One shared inventory; there are no user accounts or roles.
- A stock unit is a whole number (for example, each, box, or meter). Fractional quantities are not supported.
- SKU uniqueness follows the SQL Server database collation.
- Reorder status is a simple threshold: quantity on hand less than or equal to reorder level.
- A movement reason is text. Purchase orders, work orders, suppliers, and employees are not modeled.
- Historical stock movement records are retained. Items with history cannot be deleted.

## Questions to ask a real operations team

- What does a stock count mean in practice: available stock, total stock, or stock not already committed to jobs?
- Which units, locations, and identifier rules are already in use?
- What events change stock, who records them, and what proof or approval is required?
- Should low stock trigger a notification, a purchase request, or only a dashboard indicator?
- Are there multiple facilities, bins, suppliers, lots, serial numbers, or expiry dates?
- What ERP or purchasing system is the authoritative source for item and order data?
- What audit retention, access, and reporting rules apply?
