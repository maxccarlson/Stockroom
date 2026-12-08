# Stockroom Inventory

A small inventory application built as a .NET practice project. It replaces an informal stock spreadsheet with a searchable item list, reorder indicators, recorded quantity adjustments, and a movement history.

![screenshot](screenshot.png)

## Stack

- C# and ASP.NET Core 10 minimal APIs
- Entity Framework Core 10
- Microsoft SQL Server
- Plain HTML, CSS, and JavaScript

## Run locally

Prerequisites: .NET 10 SDK and SQL Server LocalDB (or another SQL Server instance).

```powershell
dotnet restore
dotnet run --urls http://localhost:5080
```

Open <http://localhost:5080>. The app creates the database and its tables on first start using the connection string in `appsettings.json`.

To use a different SQL Server, override the connection string with the standard .NET configuration environment variable. For example, in PowerShell:

```powershell
$env:ConnectionStrings__Inventory = "Server=localhost;Database=Inventory;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet run --urls http://localhost:5080
```

The SQL Server account must be able to create the database on first start. If the database already exists, it must have the schema described by the EF Core models. See [docs/architecture.md](docs/architecture.md) for the persistence approach and production follow-up.

## Features

- Add and edit inventory items with SKU, unit, reorder level, and location
- Search by item name, SKU, or location
- Filter items at or below their reorder level
- Record stock increases and decreases with a required reason
- Review the stock movement history for an item
- REST endpoints under `/api` for inventory integrations

## Project map

```text
Program.cs                  API routes, input checks, and app startup
Data/InventoryDbContext.cs  EF Core mapping and database indexes
Models/                     Inventory entities and API contracts
wwwroot/                    Browser interface
docs/                       Workflow, architecture, and API notes
```

## Useful docs

- [Business workflow and assumptions](docs/workflow.md)
- [Architecture and data model](docs/architecture.md)
- [REST API reference](docs/api.md)
