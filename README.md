<div align="center">

# 🏨 HotelPro — Enterprise Hotel & Hospitality ERP

**A Full-Stack, Production-Grade Hospitality Management Platform Built for Modern Hotels, Resorts & Hospitality Groups**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-0F2540?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core)
[![Entity Framework Core](https://img.shields.io/badge/EF_Core-10-512BD4?style=for-the-badge)](https://learn.microsoft.com/ef/core)
[![SQL Server](https://img.shields.io/badge/SQL_Server-Enterprise-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![React](https://img.shields.io/badge/React-TypeScript-61DAFB?style=for-the-badge&logo=react&logoColor=black)](https://react.dev/)
[![Material UI](https://img.shields.io/badge/Material_UI-Enterprise_Theme-007FFF?style=for-the-badge&logo=mui&logoColor=white)](https://mui.com/)
[![Bilingual](https://img.shields.io/badge/i18n-English_LTR_%7C_Arabic_RTL-C9A227?style=for-the-badge)](https://www.i18next.com/)

</div>

---

## Executive Overview

**HotelPro** is an end-to-end **Enterprise Resource Planning (ERP) & Property Management System (PMS)** engineered for hospitality businesses that demand **operational precision, financial integrity, and strict security governance**.

Unlike prototype dashboards or CRUD templates, HotelPro enforces real-world hospitality business rules at the database and API layers—preventing double-bookings under concurrency, protecting financial ledgers with idempotent payment processing and immutable reversals, synchronizing room readiness across Front Desk, Housekeeping, and Maintenance, and delivering executive analytics in real time.

---

## Why Hospitality Enterprises Choose HotelPro

| Enterprise Pillar | How HotelPro Delivers |
| :--- | :--- |
| **🔒 Zero Double-Booking Guarantee** | Critical reservation writes execute inside `IsolationLevel.Serializable` SQL Server transactions with overlap verification, `RowVersion` optimistic concurrency, and locked-in `DailyReservationRate` snapshots. |
| **💳 Audit-Ready Financial Integrity** | Payments enforce `IdempotencyKey` deduplication to prevent double-charging. Refunds/corrections never mutate historical records—every reversal creates an immutable `PaymentReversal` audit trail. |
| **🛡️ Granular Server-Side RBAC** | 9 specialized hospitality roles and 70+ permissions enforced directly on every API endpoint (`[HasPermission]`), backed by JWT Bearer auth, **Refresh Token Rotation**, **Reuse Detection** (automatic token-family revocation), and account lockout. |
| **🔄 Unified Operational Lifecycle** | Front Desk `Check-Out` automatically transitions rooms to `Cleaning` and dispatches Housekeeping tasks; Maintenance requests can lock rooms as `OutOfService` and exclude them from occupancy KPI denominators. |
| **📦 Controlled Inventory Ledger** | Stock levels can only change via `StockTransaction` records inside serializable transactions—blocking negative stock withdrawals and triggering automated low-stock notifications. |
| **🌍 Native Bilingual (EN / AR)** | Instant switching between **English (LTR)** and **Arabic (RTL)** powered by `i18next` and `stylis-plugin-rtl`, with full directional mirroring across navigation, forms, and data tables. |

---

## Complete 19-Module Suite

<details open>
<summary><strong>Explore All Integrated Modules</strong></summary>

1. **Executive Dashboard** — Live occupancy rate (excluding `OutOfService` rooms), room status distribution, 6-month Revenue vs. Expenses Recharts analytics, recent reservations, and low-stock alerts.
2. **Room & Floor Map Management** — Table, Cards, and interactive **Floor Map** views with real-time status tracking (`Available`, `Occupied`, `Reserved`, `Cleaning`, `Maintenance`, `OutOfService`).
3. **Dynamic Pricing Engine** — Rate plans (percentage/fixed discounts, weekend multipliers, long-stay discounts), seasonal rate overrides, and instant price quote calculation.
4. **Reservations & Concurrency Control** — Multi-room bookings, guest linking, status history audit, and double-booking prevention.
5. **Interactive Booking Calendar** — Day, Week, and Month timeline views across all rooms.
6. **Front Desk Operations** — Today's Arrivals & Departures, ID verification, security deposits, Check-In, and Check-Out.
7. **Guest Directory & Privacy** — Guest profiles, VIP tagging, and permission-gated access to sensitive identity fields.
8. **Guest Services** — Service catalog and service requests with direct invoice billing.
9. **Housekeeping** — Priority-based cleaning tasks synchronized with room availability.
10. **Maintenance** — Issue reporting, technician assignment, `OutOfService` room locking, and resolution workflows.
11. **Billing & Invoicing** — Automated reservation invoicing, itemized charges, tax calculation, and balance tracking.
12. **Payments & Reversals** — Idempotent payment recording (`Cash`, `Card`, `BankTransfer`, `Other`) and audited reversals.
13. **Expenses & Finance** — Categorized expenses, approval workflows, revenue ledger, and net financial summaries.
14. **Human Resources** — Departments, employee directory, attendance tracking, and leave request approvals.
15. **Inventory Management** — Categories, SKUs, minimum stock alerts, and immutable `StockTransaction` history.
16. **Procurement & Suppliers** — Supplier management, purchase orders, and automated stock receipting.
17. **Notifications Center** — Real-time unread counter and alerts for bookings, arrivals, housekeeping, maintenance, and low stock.
18. **Reports & CSV Export** — 11 operational & financial reports with filtering, pagination, and UTF-8 CSV export.
19. **Users, Roles, Permissions & Audit Logs** — Full user lifecycle, dynamic role-permission matrix editor, and security audit trail.

</details>

---

## Architecture & Technology Stack

HotelPro strictly adheres to **Clean Architecture** with clear separation of concerns:

```
HotelPro/
├── backend/
│   ├── HotelPro.Domain/          # Core Entities, Enums, Exceptions, RoleNames, PermissionsCatalog
│   ├── HotelPro.Application/     # DTOs, Service Interfaces, FluentValidation, Pagination
│   ├── HotelPro.Infrastructure/  # ApplicationDbContext, Fluent API, Migrations, Services, DbInitializer
│   ├── HotelPro.API/             # REST Controllers, GlobalExceptionHandlerMiddleware, RBAC Policies, Swagger
│   └── HotelPro.Tests/           # xUnit + WebApplicationFactory Integration Tests (SQL Server LocalDB)
├── frontend/
│   └── hotelpro-react/           # React, TypeScript, Vite, MUI, TanStack Query, Zustand, Zod, i18next, Recharts
└── docs/                         # Architecture, Database ERD, API Reference, Security & User Guides
```

### Technology Stack

- **Backend**: ASP.NET Core 10 Web API, C#, Entity Framework Core 10, Microsoft SQL Server, ASP.NET Core Identity, JWT Bearer Authentication, FluentValidation, Serilog, Swashbuckle (OpenAPI/Swagger), xUnit, `Microsoft.AspNetCore.Mvc.Testing`.
- **Frontend**: React, TypeScript, Vite, Material UI (MUI), Emotion (`stylis-plugin-rtl`), React Router, TanStack Query, Zustand, Axios (with automatic refresh token rotation), React Hook Form, Zod, i18next, Recharts, Lucide React, Day.js.

---

## Quick Start

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Microsoft SQL Server / SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- [Node.js 20+](https://nodejs.org/) & npm

### 1. Start the Backend API
```powershell
cd backend/HotelPro.API
dotnet run
```
On first startup in `Development`, Entity Framework Core automatically applies migrations to `HotelProEnterpriseDb` and seeds realistic operational & financial data via [`DbInitializer.cs`](backend/HotelPro.Infrastructure/Persistence/DbInitializer.cs).
- **API Base URL**: `http://localhost:5150`
- **Swagger UI**: `http://localhost:5150/swagger`

### 2. Start the React Frontend
```powershell
cd frontend/hotelpro-react
npm install
npm run dev
```
- **Web App URL**: `http://localhost:5173`

### 3. Run Integration Tests
```powershell
dotnet test backend/HotelPro.Tests/HotelPro.Tests.csproj
```
The xUnit + `WebApplicationFactory` test suite verifies authentication, refresh token reuse detection, RBAC enforcement, double-booking prevention, idempotent payments & reversals, negative-stock protection, dashboard KPIs, and CSV report exports against SQL Server LocalDB.

---

## Development Demo Accounts

> **Security Notice**: Demo accounts and `DbInitializer` execute **only** when `ASPNETCORE_ENVIRONMENT=Development`. Production deployments must configure `Jwt:SecretKey` and database connection strings via Environment Variables or User Secrets.

All development accounts share the password **`HotelPro@2026!`** (and can be quick-filled directly from the Login screen):

| Role | Email | Primary Scope |
| :--- | :--- | :--- |
| **SuperAdmin** | `superadmin@hotelpro.com` | Full system & permission matrix administration |
| **HotelManager** | `manager@hotelpro.com` | Executive operations, finance, HR, inventory & reports |
| **Receptionist** | `reception@hotelpro.com` | Reservations, guests, front desk Check-In/Out & billing |
| **Accountant** | `accountant@hotelpro.com` | Invoices, payments, reversals, expenses & financial reports |
| **HousekeepingSupervisor** | `hk.supervisor@hotelpro.com` | Housekeeping task assignment & room readiness |
| **HousekeepingStaff** | `hk.staff@hotelpro.com` | Room cleaning execution |
| **MaintenanceManager** | `maint.manager@hotelpro.com` | Maintenance dispatch, `OutOfService` control & closure |
| **MaintenanceTechnician** | `maint.tech@hotelpro.com` | Maintenance ticket execution |
| **ServiceStaff** | `service@hotelpro.com` | Guest service fulfillment |

---

## Documentation

- [System Architecture](docs/Architecture/ARCHITECTURE.md)
- [Database Design & ERD](docs/Database/DATABASE_ERD.md)
- [API Reference](docs/API/API_REFERENCE.md)
- [Roles & Permissions (RBAC)](docs/Security/ROLES_AND_PERMISSIONS.md)
- [Installation & User Guide](docs/UserGuide/USER_AND_INSTALL_GUIDE.md)
