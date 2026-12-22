# Pharmacy Management System — Database Architecture

## 1. Dual-Provider Separation

| Deployment Mode | Provider | Infrastructure Assembly | Migration Assembly |
|---|---|---|---|
| Standalone Desktop | SQLite (WAL mode) | `Pharmacy.Infrastructure` | `Pharmacy.Infrastructure` |
| Central / LAN Server | PostgreSQL | `Pharmacy.Server.Infrastructure` | `Pharmacy.Server.Infrastructure` |

### Key Rules
1. **Shared Domain Model**: Both `PharmacyDbContext` (SQLite) and `PharmacyServerDbContext` (PostgreSQL) map the exact same `Pharmacy.Domain.Entities` classes.
2. **Never Share SQLite Over Network**: Multi-user LAN and web administration **always** use PostgreSQL via `Pharmacy.Api`.
3. **Separate Migrations**: SQLite migrations never run against PostgreSQL, and PostgreSQL migrations never run against SQLite.
4. **Server-Only Entities**: Refresh tokens (`ServerRefreshToken`) and server-side sync inbox/conflict tracking (`SyncInboxEvent`) live in `Pharmacy.Server.Infrastructure` without polluting local desktop SQLite schemas.
5. **Financial & Stock Integrity**: All money and quantity columns use `decimal(18,4)` / `decimal(18,2)` precision, UTC timestamps, GUID primary keys, and explicit database transactions.
