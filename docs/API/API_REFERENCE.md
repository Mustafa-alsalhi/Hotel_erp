# HotelPro — API Reference

All endpoints (except `/api/auth/login` and `/api/auth/refresh`) require `Authorization: Bearer <token>` and enforce `[HasPermission(...)]`.

- **Auth**: `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/auth/me`, `POST /api/auth/change-password`
- **Users & RBAC**: `GET/POST/PUT /api/users`, `POST /api/users/{id}/lock`, `GET /api/users/roles`, `GET /api/users/permissions`, `GET/PUT /api/users/roles/{roleId}/permissions`, `GET /api/users/audit-logs`
- **Hotel Settings**: `GET/PUT /api/hotel-settings`
- **Rooms & Types**: `GET/POST/PUT/DELETE /api/rooms`, `PATCH /api/rooms/{id}/status`, `GET /api/rooms/available`, `GET/POST/PUT/DELETE /api/rooms/types`
- **Guests**: `GET/POST/PUT/DELETE /api/guests`
- **Pricing**: `GET/POST/PUT /api/pricing/rate-plans`, `GET/POST/PUT /api/pricing/seasonal-rates`, `POST /api/pricing/quote`
- **Reservations & Calendar**: `GET/POST/PUT /api/reservations`, `POST /api/reservations/{id}/confirm`, `POST /api/reservations/{id}/cancel`, `GET /api/reservations/calendar`
- **Front Desk**: `GET /api/front-desk/arrivals`, `GET /api/front-desk/departures`, `POST /api/front-desk/check-in`, `POST /api/front-desk/check-out`
- **Guest Services**: `GET/POST/PUT /api/guest-services/catalog`, `GET/POST/PATCH /api/guest-services/requests`
- **Housekeeping & Maintenance**: `GET/POST/PATCH /api/housekeeping`, `GET/POST/PATCH /api/maintenance`
- **Billing & Finance**: `GET /api/billing/invoices`, `POST /api/billing/invoices/{id}/items`, `GET/POST /api/billing/payments`, `POST /api/billing/payments/{id}/reverse`, `GET /api/finance/summary`, `GET/POST/PUT /api/finance/expenses`, `POST /api/finance/expenses/{id}/approve`
- **HR & Inventory**: `GET/POST /api/hr/departments`, `GET/POST/PUT /api/hr/employees`, `GET/POST /api/hr/attendance`, `GET/POST /api/hr/leaves`, `POST /api/hr/leaves/{id}/review`, `GET/POST/PUT /api/inventory/items`, `GET/POST /api/inventory/transactions`, `GET/POST/PUT /api/inventory/suppliers`, `GET/POST /api/inventory/purchase-orders`, `POST /api/inventory/purchase-orders/{id}/receive`
- **Dashboard, Reports, Notifications**: `GET /api/dashboard/summary`, `GET /api/reports/{reportType}`, `GET /api/reports/{reportType}/export`, `GET /api/notifications`, `GET /api/notifications/unread-count`, `POST /api/notifications/{id}/read`, `POST /api/notifications/read-all`
