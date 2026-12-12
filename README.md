# mini-erp

[![CI](https://github.com/omerfarukkilicybs/mini-erp/actions/workflows/ci.yml/badge.svg)](https://github.com/omerfarukkilicybs/mini-erp/actions/workflows/ci.yml)

An Inventory & Stock Movement Tracking backend built with **C# (.NET 10)**, **ASP.NET Core Web API**, **PostgreSQL (Npgsql Transactions)**, **Docker Compose**, and **GitHub Actions CI**.

## Features

- Product catalog with unique SKU enforcement and minimum stock threshold (`IsLowStock`)
- Immutable stock movement ledger (`In` / `Out`) with negative-stock prevention
- Transactional PostgreSQL persistence (`BEGIN` / `SELECT ... FOR UPDATE` / `COMMIT`)
- Automatic `InMemoryInventoryService` fallback when `DATABASE_URL` is not set

Transaction flow: [docs/workflow.md](docs/workflow.md)

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/health` | Service health check |
| `GET` | `/api/products` | List all products |
| `GET` | `/api/products/low-stock` | List products at or below `MinStockLevel` |
| `GET` | `/api/products/{id}` | Get product by ID |
| `POST` | `/api/products` | Create product (`409` on duplicate SKU) |
| `POST` | `/api/products/{id}/movements` | Record stock `In`/`Out` movement (`400` if insufficient stock) |
| `GET` | `/api/products/{id}/movements` | Get movement history for a product |
| `GET` | `/api/orders` | List all multi-item orders |
| `POST` | `/api/orders` | Place an atomic multi-item order (`ROLLBACK` on insufficient stock) |

## Run with Docker Compose (API + PostgreSQL)

```bash
cp .env.example .env
docker compose up -d --build
```

## Run Locally (.NET 10)

```bash
dotnet test Inventory.Tests
dotnet run --project Inventory.Api
```

## Architecture Decisions

- [0001 - Use PostgreSQL Transactions with Row-Level Locking for Stock Movements](docs/adr/0001-postgres-transactions.md)