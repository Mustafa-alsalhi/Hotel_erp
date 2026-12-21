# HotelPro — Installation & User Guide

## Prerequisites
- .NET 10 SDK (`10.0.x`)
- Microsoft SQL Server or SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- Node.js 20+ & npm

## Running Locally
1. Start the Backend API:
   ```powershell
   dotnet run --project backend/HotelPro.API
   ```
   On first startup in `Development`, EF Core applies migrations automatically and `DbInitializer` seeds the 9 roles, permissions, demo accounts, 20 rooms, sample reservations, invoices, inventory, and employees.
2. Start the React Frontend:
   ```powershell
   cd frontend/hotelpro-react
   npm run dev
   ```
3. Open the application in your browser, select any demo account from the quick-fill dropdown (or enter credentials), and switch between English (LTR) and Arabic (RTL) anytime using the topbar language toggle.
