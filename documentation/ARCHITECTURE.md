# Pharmacy Management System — Platform Architecture

## 1. Overview

The Pharmacy Management System (PMS) is structured as a **unified modular platform** supporting:
- **Offline-First Windows Desktop (`Pharmacy.Desktop`)**: Standalone SQLite workstation for daily POS, dispensing, inventory, purchasing, and cash management with zero internet dependency.
- **Centralized / LAN Backend API (`Pharmacy.Api` + `Pharmacy.Server.Infrastructure`)**: ASP.NET Core 10 REST API backed by PostgreSQL for multi-branch synchronization, centralized administration, reporting, and mobile/web clients.
- **Web Admin Dashboard (`pharmacy-admin`)**: React + TypeScript + Vite administration portal communicating exclusively with `Pharmacy.Api` over HTTPS.

## 2. Solution Architecture Diagram

```mermaid
flowchart TB
    subgraph Clients
        Desktop["WPF Desktop (.NET 10)\nOffline-First SQLite"]
        Admin["Web Admin Dashboard\nReact + TypeScript + Vite"]
        Mobile["Future Mobile / POS Clients"]
    end

    subgraph Shared["Shared Core (.NET Standard 2.0)"]
        Domain["Pharmacy.Domain\nEntities, Value Rules"]
        App["Pharmacy.Application\nAbstractions, Security, Services"]
        Contracts["Pharmacy.Contracts\nDTOs, API & Sync Contracts"]
        Validation["Pharmacy.Validation\nDomain & Input Validators"]
    end

    subgraph DesktopInfra["Desktop Persistence"]
        LocalInfra["Pharmacy.Infrastructure\nEF Core 10 + SQLite (WAL)"]
        SQLite[(Local SQLite DB\n%LOCALAPPDATA%)]
    end

    subgraph Backend["Backend Server (.NET 10)"]
        Api["Pharmacy.Api\nREST /api/v1/, JWT, RBAC, Rate Limit"]
        ServerInfra["Pharmacy.Server.Infrastructure\nEF Core 10 + PostgreSQL"]
        Postgres[(Central / Branch PostgreSQL)]
    end

    Desktop --> LocalInfra
    Desktop --> Shared
    LocalInfra --> SQLite
    LocalInfra --> Shared

    Admin -->|HTTPS + JWT| Api
    Mobile -->|HTTPS + JWT| Api
    Desktop -->|Outbox Sync / HTTPS| Api

    Api --> ServerInfra
    Api --> Shared
    ServerInfra --> Postgres
    ServerInfra --> Shared
```

## 3. Shared Core Reuse Strategy

All core domain entities, permission keys (`PermissionKeys`), DTOs, and pure business rules live in `src/Shared/` targeting `.NET Standard 2.0`:
- **`Pharmacy.Domain`**: Core entities (`Product`, `ProductBatch`, `Sale`, `StockBalance`, `StockMovement`, `PurchaseOrder`, `GoodsReceipt`, `User`, `Role`, `Permission`, `AuditLog`, `SyncOutboxEvent`, etc.).
- **`Pharmacy.Application`**: Service interfaces (`IAuthenticationService`, `IProductService`, `IInventoryService`, `IPosService`, `IPurchasingService`, `ISupplierService`, `IOrganizationService`, `IUserManagementService`, `ICashService`, `IReportService`, `IAuditService`, `ISyncService`) and `PermissionKeys`.
- **`Pharmacy.Contracts`**: Request/response DTOs shared across Desktop, API, and Sync.
- **`Pharmacy.Validation`**: Shared validation rules.

Neither `Pharmacy.Api` nor `Pharmacy.Server.Infrastructure` duplicates tax, stock, FEFO, pricing, or permission rules.
