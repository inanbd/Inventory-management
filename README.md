# Inventory Management

A multi-module inventory management web application built with **ASP.NET Core MVC on .NET 10**, **Entity Framework Core**, **SQL Server**, and **ASP.NET Core Identity**.

## Features

- **Authentication & authorization** — ASP.NET Core Identity with `Owner` and `Member` roles.
- **Company module** — each user belongs to a single company. The first user creates the company (basic info + logo upload) and becomes its Owner.
- **Team / invitations** — Owners invite users by email; invitees register via a unique invite link and join the company automatically.
- **Inventory module** — add equipment, edit details, and adjust stock (in/out) with a full stock-movement audit trail.
- **Customer module** — manage customer contact and tax details.
- **Invoice module** — create invoices for a customer using inventory items, with line items, tax, and live totals. Customers **and** equipment can be created inline from the invoice screen. Issuing an invoice reduces stock automatically.
- **Dashboard** — at-a-glance counts, low-stock indicator, outstanding total, and recent invoices.

## Project structure

```
InventoryManagement.sln
src/InventoryManagement.Web/
├── Controllers/        # Account, Company, Invitations, Inventory, Customers, Invoices, Dashboard
├── Data/               # ApplicationDbContext, DbSeeder, Migrations
├── Models/
│   ├── Entities/       # Company, ApplicationUser, Equipment, StockMovement, Customer, Invoice, InvoiceLine
│   └── ViewModels/     # Form/edit view models per module
├── Services/           # CurrentUserContext (resolves the signed-in user's company)
└── Views/              # Razor views per module
```

All company-scoped controllers derive from `CompanyScopedController`, which guarantees the
signed-in user belongs to a company and exposes the current `CompanyId` so every query is
isolated to that company's data.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server. Any of:
  - **SQL Server LocalDB** (Windows) — used by the default `appsettings.json` connection string.
  - **Docker** — `docker compose up -d` starts SQL Server 2022 (used by `appsettings.Development.json`).
  - An existing SQL Server instance — update the `DefaultConnection` connection string.

## Running locally

### Option A — Docker SQL Server (cross-platform)

```bash
# 1. Start SQL Server
docker compose up -d

# 2. Run the app (Development env uses the Docker connection string)
dotnet run --project src/InventoryManagement.Web
```

### Option B — LocalDB (Windows)

```bash
# Uses the default appsettings.json connection string (LocalDB)
dotnet run --project src/InventoryManagement.Web --environment Production
```

The database is created and migrated automatically on startup (`DbSeeder.SeedAsync`),
which also seeds the `Owner` and `Member` roles.

Then browse to the URL shown in the console (e.g. `https://localhost:5001`).

## First-run flow

1. Register an account.
2. You'll be prompted to **create your company** (you become the Owner).
3. From **Team**, invite teammates — share the generated invite link so they can register and join.
4. Add **Inventory** items and **Customers**, then create **Invoices**.

## Database migrations

```bash
# Add a migration
dotnet ef migrations add <Name> --project src/InventoryManagement.Web

# Apply migrations manually (also runs automatically at startup)
dotnet ef database update --project src/InventoryManagement.Web
```

## Notes

- Connection strings are environment-specific: `appsettings.json` targets LocalDB,
  `appsettings.Development.json` targets the Docker SQL Server. Override `DefaultConnection`
  for your own environment.
- Uploaded company logos are stored under `wwwroot/uploads/logos` (git-ignored).
