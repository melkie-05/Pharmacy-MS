# Pharmacy Management System — API Design (`/api/v1/`)

## 1. Conventions

- **Base Route Prefix**: `/api/v1/` (URL-segment API versioning via `Asp.Versioning.Mvc`).
- **Response Format**:
  - Single resource / action: `ApiResponse<T>` (`Success`, `Data`, `Message`, `Errors`, `TraceId`).
  - Paginated list: `PagedResponse<T>` (`Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`).
  - Errors: RFC 7807 `ProblemDetails` returned consistently by `GlobalExceptionMiddleware`.
- **Context Headers**:
  - `Authorization: Bearer <access_token>`
  - `X-Organization-Id: <guid>` (optional override for multi-org admins; validated against user scope)
  - `X-Branch-Id: <guid>` (active branch context)
  - `Idempotency-Key: <uuid>` (required on sync & mutating transactional endpoints)

## 2. Security & Authentication

- **Access Token**: Short-lived signed JWT containing `sub` (User ID), `unique_name` (Username), `org_id`, `branch_id`, `role`, and `permission` claims mapped from `PermissionKeys`.
- **Refresh Token**: Cryptographically random token stored **only as a SHA-256 hash** in PostgreSQL (`ServerRefreshTokens`), supporting rotation on every refresh and immediate revocation on logout or security events.
- **Password Hashing**: `PBKDF2-HMAC-SHA256` (`100,000` iterations, 16-byte random salt) matching `Pharmacy.Infrastructure` so credentials remain compatible.

## 3. Planned Endpoint Groups (`/api/v1/`)

| Module | Base Route | Key Operations |
|---|---|---|
| Health | `/api/v1/health` | Liveness & DB readiness |
| Auth | `/api/v1/auth` | `POST login`, `POST refresh`, `POST logout`, `GET me`, `POST change-password` |
| Organization | `/api/v1/organizations`, `/api/v1/branches`, `/api/v1/warehouses`, `/api/v1/devices` | Org profile, branches, warehouses, device registration |
| Users & RBAC | `/api/v1/users`, `/api/v1/roles`, `/api/v1/permissions` | User CRUD, activation, role & permission assignment |
| Catalogue | `/api/v1/products`, `/api/v1/categories`, `/api/v1/units` | Products, batches, barcodes, pricing |
| Suppliers & Purchasing | `/api/v1/suppliers`, `/api/v1/purchase-orders`, `/api/v1/goods-receipts` | Suppliers, PO lifecycle, GRN receiving |
| Inventory | `/api/v1/inventory` | Balances, movements, adjustments, counts, transfers, expiry |
| Sales & Cash | `/api/v1/sales`, `/api/v1/cash-shifts` | Sales, returns, payments, shift reconciliation |
| Customers & Rx | `/api/v1/customers`, `/api/v1/prescriptions` | Restricted by clinical permissions |
| Reports & Audit | `/api/v1/reports`, `/api/v1/audit-logs` | Sales/Inventory/Finance/Audit exports |
| Sync | `/api/v1/sync` | Device registration, outbox push, delta pull, conflict review |
