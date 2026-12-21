# HotelPro — Roles & Permissions (RBAC)

HotelPro implements 9 roles and 70 granular permissions defined in `PermissionsCatalog.cs`:

1. **SuperAdmin**: Full system access across all modules including role permission management.
2. **HotelManager**: Full operational, financial, HR, inventory, and reporting access.
3. **Receptionist**: Dashboard, Rooms, Guests (including sensitive IDs), Reservations, Check-In/Check-Out, Guest Services, Invoices & Payments.
4. **Accountant**: Dashboard (with Finance), Invoices, Payments & Payment Reversals, Expenses & Approvals, Financial Reports & CSV Export.
5. **HousekeepingSupervisor**: Dashboard, Rooms & Status management, Housekeeping task creation/assignment/updates, Maintenance reporting.
6. **HousekeepingStaff**: Dashboard, Rooms view, Housekeeping task execution.
7. **MaintenanceManager**: Dashboard, Rooms & Status management, Maintenance request assignment & approval/closure.
8. **MaintenanceTechnician**: Dashboard, Rooms view, Maintenance request execution.
9. **ServiceStaff**: Dashboard, Rooms view, Guest Service request fulfillment.
