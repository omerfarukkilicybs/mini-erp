# 0001 - Use PostgreSQL Transactions with Row-Level Locking for Stock Movements

## Context

Updating stock quantity and inserting an audit row into `stock_movements` are two separate SQL operations.
Without a transaction, a crash between them corrupts inventory counts; without row locking, concurrent requests can drive stock negative.

## Decision

Wrap every movement in `NpgsqlTransaction` (`BEGIN` / `COMMIT` / `ROLLBACK`) and lock the target row via `SELECT ... FOR UPDATE`.
Keep `IInventoryService` so the API runs with `InMemoryInventoryService` when `DATABASE_URL` is unset.

## Consequences

- Atomic inventory updates and a guaranteed audit trail (`products` + `stock_movements`).
- Concurrent `Out` requests cannot cause negative stock; database `CHECK (stock_quantity >= 0)` acts as a second safety net.