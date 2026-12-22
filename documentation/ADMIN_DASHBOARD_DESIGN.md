# Pharmacy Management System — Admin Dashboard Design

## 1. Technology Stack

- **Framework**: React + TypeScript + Vite
- **UI & Styling**: Tailwind CSS + shadcn/ui-style accessible primitives (Navy `#0F293A` & Teal `#0D9488` design system matching `Pharmacy.Desktop`)
- **Data & Forms**: TanStack Query, React Router, React Hook Form + Zod
- **API Client**: Centralized Axios/Fetch wrapper with JWT bearer injection, automatic 401 refresh-token rotation, branch context headers (`X-Branch-Id`), and standardized error normalization.

## 2. Layout & Navigation

- **Collapsible Sidebar** grouped by domain (Overview, Organization & Branches, Users & RBAC, Catalogue & Supply, Inventory & Expiry, Sales & Cash, Reports & Audit, Devices & Sync, Settings).
- **Top Header**: Organization & Branch switcher, Global Search, Notifications, User Profile, and Sign Out.
- **Permission-Gated Routes**: Every route and action checks `PermissionKeys` claims from `/api/v1/auth/me` on the UI **and** is enforced by `[RequirePermission(...)]` on `Pharmacy.Api`.

## 3. Planned Modules (28 Screens)

1. Login
2. Dashboard
3. Organizations
4. Branches
5. Warehouses
6. Users
7. Roles & Permissions
8. Products
9. Categories
10. Suppliers
11. Purchase Orders
12. Goods Receiving
13. Inventory
14. Batch & Expiry Monitoring
15. Stock Transfers
16. Sales
17. Payments
18. Customers
19. Prescriptions
20. Cash Management
21. Financial Reports
22. Inventory Reports
23. Sales Reports
24. Audit Logs
25. Devices
26. Synchronization Monitoring
27. Notifications
28. System Settings
