# HotelPro — Database Design & ERD

```mermaid
erDiagram
    ApplicationUser ||--o{ RefreshToken : has
    ApplicationRole ||--o{ RolePermission : has
    Permission ||--o{ RolePermission : granted_in
    RoomType ||--o{ Room : categorizes
    Room ||--o{ RoomAmenity : has
    Guest ||--o{ GuestDocument : owns
    Guest ||--o{ Reservation : books
    Reservation ||--o{ ReservationRoom : includes
    Room ||--o{ ReservationRoom : assigned_to
    Reservation ||--o{ DailyReservationRate : locks_rate
    Reservation ||--o{ ReservationStatusHistory : tracks
    Reservation ||--|| Invoice : generates
    Invoice ||--o{ InvoiceItem : contains
    Invoice ||--o{ Payment : receives
    Payment ||--o| PaymentReversal : reversed_by
    Department ||--o{ Employee : employs
    InventoryCategory ||--o{ InventoryItem : groups
    InventoryItem ||--o{ StockTransaction : tracks
    Supplier ||--o{ PurchaseOrder : fulfills
    PurchaseOrder ||--o{ PurchaseOrderItem : contains
```

## Key Integrity Constraints
- **Unique Indexes**: `Room.RoomNumber`, `RoomType.Code`, `Reservation.ReservationNumber`, `Invoice.InvoiceNumber`, `Payment.IdempotencyKey`, `RefreshToken.TokenHash`, `InventoryItem.Sku`, `Employee.EmployeeCode`.
- **Optimistic Concurrency**: `RowVersion` (`IsRowVersion()`) on `Room`, `Reservation`, `Invoice`, and `InventoryItem`.
- **Serializable Transactions**: Used in `ReservationService.CreateReservationAsync`, `FrontDeskService`, `BillingService.RecordPaymentAsync`, `BillingService.ReversePaymentAsync`, and `InventoryProcurementService.RecordStockTransactionAsync`.
