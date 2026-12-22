# Pharmacy Management System — Deployment Guide

## 1. Topology Options

1. **Standalone Workstation**: Install `Pharmacy.Desktop` on Windows 10/11 (`.NET 10`). Local SQLite DB is stored in `%LOCALAPPDATA%\PharmacyManagementSystem\pharmacy.db`.
2. **LAN / Central Server**: Deploy `Pharmacy.Api` (`.NET 10`), `pharmacy-admin` (static Vite bundle behind Nginx/IIS/Reverse Proxy), and PostgreSQL 16+.

## 2. Required Environment Variables (`Pharmacy.Api`)

- `ConnectionStrings__CentralPostgres`: PostgreSQL connection string.
- `Jwt__SigningKey`: Minimum 32-byte cryptographically random secret (never commit to source control).
- `Jwt__Issuer` / `Jwt__Audience`: Token issuer and audience.
- `Cors__AllowedOrigins__0`: Exact origin of the Admin Dashboard (e.g., `https://admin.yourpharmacy.et`).
- `ASPNETCORE_ENVIRONMENT`: `Production` in live environments (disables Swagger UI and enables HSTS).

## 3. Database Migration Commands

```powershell
# Server PostgreSQL migrations (run only against PostgreSQL)
dotnet ef migrations add InitialServerSchema --project src/Backend/Pharmacy.Server.Infrastructure --startup-project src/Backend/Pharmacy.Api
dotnet ef database update --project src/Backend/Pharmacy.Server.Infrastructure --startup-project src/Backend/Pharmacy.Api
```
