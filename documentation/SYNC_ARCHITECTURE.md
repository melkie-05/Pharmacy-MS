# Pharmacy Management System — Synchronization Architecture

## 1. Core Principles

1. **Offline-First Desktop**: Workstations (`Pharmacy.Desktop`) operate against local SQLite (`WAL` mode) with zero internet dependency.
2. **Never Share SQLite Over Network**: Multi-PC LAN and centralized web admin always use `Pharmacy.Api` + PostgreSQL (`PharmacyServerDbContext`).
3. **Immutable Financial & Stock Ledger**: Never overwrite stock balances or posted sales using last-write-wins. All changes use append-only movements, idempotency keys, and reversal/adjustment workflows.

## 2. Synchronization Flow

```mermaid
sequenceDiagram
    participant Desktop as Desktop Workstation (SQLite)
    participant Outbox as Local SyncOutboxEvents
    participant API as Pharmacy.Api (/api/v1/sync)
    participant Inbox as Server SyncInboxEvents (PostgreSQL)

    Desktop->>Outbox: Commit Sale / StockMovement + OutboxEvent (IdempotencyKey)
    Outbox->>API: POST /api/v1/sync/push (DeviceId, BranchId, Events[])
    API->>Inbox: Check IdempotencyKey (deduplicate)
    alt New Event & No Conflict
        API->>Inbox: Record Accepted + Apply Domain Transaction
        API-->>Outbox: Ack (Accepted)
    else Stock / Price / Version Conflict
        API->>Inbox: Record Conflict + Reason
        API-->>Outbox: Ack (Conflict - Requires Review)
    end
```

## 3. Conflict & Retry Rules

- Every outbox event carries a stable `UUID` `IdempotencyKey`, `DeviceId`, `BranchId`, `EntityName`, `EntityId`, `OperationType`, and `PayloadJson`.
- Duplicate pushes with the same `IdempotencyKey` return the prior server status without re-applying side effects.
- Failed network/5xx pushes remain `Pending` / `Retrying` with exponential backoff.
- Conflicting events are surfaced in both Desktop (`SyncCenterView`) and Admin (`synchronization` feature) for manual reconciliation or reversal.
