# HotelPro — Enterprise Hotel Management System

HotelPro is a full-stack, enterprise-grade Hotel & Hospitality Management System built from scratch with **ASP.NET Core 10 Web API**, **Clean Architecture**, **Entity Framework Core 10**, **Microsoft SQL Server**, and **React 19 + TypeScript + Material UI**.

## Key Features

- **Security & RBAC**: ASP.NET Core Identity, JWT Bearer Authentication, Refresh Token Rotation with Reuse Detection & Token Family Revocation, Account Lockout, 9 Roles, and 70+ granular permissions enforced server-side via `[HasPermission]`.
- **Executive Dashboard**: Real-time KPIs computed from SQL Server (excluding `OutOfService` rooms from occupancy rate), 6-month Revenue vs. Expenses chart, recent reservations, and low-stock alerts.
- **Room Management**: Room Types, Rooms, Amenities, Table/Cards/Interactive **Floor Map** views, and operational status tracking (`Available`, `Occupied`, `Reserved`, `Cleaning`, `Maintenance`, `OutOfService`).
- **Reservations & Double-Booking Prevention**: Multi-room reservations, `IsolationLevel.Serializable` transactions, overlapping date checks, and locked-in `DailyReservationRate` snapshots.
- **Dynamic Pricing**: Rate Plans (percentage/fixed discounts, weekend multipliers, long-stay discounts), Seasonal Rates, and instant Price Quote calculator.
- **Booking Calendar**: Interactive Day / Week / Month views across all rooms.
- **Front Desk**: Today's Arrivals & Departures, Check-In with ID verification & security deposit, Check-Out with automatic Housekeeping task creation.
- **Guest Services, Housekeeping & Maintenance**: Service catalog & requests billed to invoices, Housekeeping tasks synced with room readiness, Maintenance requests with `OutOfService` control.
- **Billing & Financial Integrity**: Invoices, Payments with `IdempotencyKey` duplicate prevention, immutable `PaymentReversal` records, Revenue tracking, and Expense approvals.
- **HR & Inventory/Procurement**: Departments, Employees, Attendance, Leave Requests, Inventory Items, Suppliers, Purchase Orders, and mandatory `StockTransaction` ledger preventing negative stock.
- **Reports & Bilingual UI**: 11 operational & financial reports with UTF-8 CSV export, full **English (LTR) & Arabic (RTL)** support via `i18next`.

## Technology Stack

- **Backend**: ASP.NET Core 10, C#, Clean Architecture, EF Core 10, SQL Server, ASP.NET Core Identity, JWT Bearer, FluentValidation, Serilog, Swashbuckle/Swagger, xUnit, `WebApplicationFactory`.
- **Frontend**: React, TypeScript, Vite, Material UI (MUI), React Router, TanStack Query, Zustand, Axios, React Hook Form, Zod, i18next, Recharts, Lucide React, Day.js.

## Project Structure

```
HotelPro/
├── backend/
│   ├── HotelPro.Domain/          # Entities, Enums, Exceptions, RoleNames, PermissionsCatalog
│   ├── HotelPro.Application/     # DTOs, Service Interfaces, Validators, Pagination
│   ├── HotelPro.Infrastructure/  # ApplicationDbContext, Fluent API, Migrations, Services, DbInitializer
│   ├── HotelPro.API/             # Controllers, Middleware, Authorization, Program.cs
│   └── HotelPro.Tests/           # xUnit + WebApplicationFactory Integration Tests
├── frontend/
│   └── hotelpro-react/           # React + TypeScript + Vite + MUI + i18next
└── docs/                         # Architecture, Database ERD, API, Security, User Guide
```

## Setup & Running

### 1. Backend (ASP.NET Core 10 + SQL Server)
```powershell
cd backend
dotnet restore
dotnet ef database update --project HotelPro.Infrastructure --startup-project HotelPro.API
dotnet run --project HotelPro.API
```
Swagger UI is available in Development at `/swagger`.

### 2. Frontend (React + TypeScript)
```powershell
cd frontend/hotelpro-react
npm install
npm run dev
```

### 3. Running Tests
```powershell
dotnet test backend/HotelPro.Tests/HotelPro.Tests.csproj
```

## Development Demo Accounts (Password: `HotelPro@2026!`)

| Role | Email |
|---|---|
| SuperAdmin | `superadmin@hotelpro.com` |
| HotelManager | `manager@hotelpro.com` |
| Receptionist | `reception@hotelpro.com` |
| Accountant | `accountant@hotelpro.com` |
| HousekeepingSupervisor | `hk.supervisor@hotelpro.com` |
| HousekeepingStaff | `hk.staff@hotelpro.com` |
| MaintenanceManager | `maint.manager@hotelpro.com` |
| MaintenanceTechnician | `maint.tech@hotelpro.com` |
| ServiceStaff | `service@hotelpro.com` |

> **Security Note**: Demo accounts and `DbInitializer` run **only** when `ASPNETCORE_ENVIRONMENT=Development`. Production secrets (`Jwt:SecretKey`, connection strings) must be provided via Environment Variables or User Secrets.
