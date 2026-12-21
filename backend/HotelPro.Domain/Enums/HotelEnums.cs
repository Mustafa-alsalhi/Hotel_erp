namespace HotelPro.Domain.Enums;

public enum RoomStatus
{
    Available = 1,
    Occupied = 2,
    Reserved = 3,
    Cleaning = 4,
    Maintenance = 5,
    OutOfService = 6
}

public enum ReservationStatus
{
    Pending = 1,
    Confirmed = 2,
    CheckedIn = 3,
    CheckedOut = 4,
    Cancelled = 5,
    NoShow = 6
}

public enum HousekeepingTaskStatus
{
    Pending = 1,
    Assigned = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Urgent = 4
}

public enum MaintenanceStatus
{
    Open = 1,
    Assigned = 2,
    InProgress = 3,
    Resolved = 4,
    Closed = 5
}

public enum GuestServiceRequestStatus
{
    Pending = 1,
    Assigned = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum InvoiceStatus
{
    Draft = 1,
    Issued = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    BankTransfer = 3,
    Other = 4
}

public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2
}

public enum EmployeeStatus
{
    Active = 1,
    OnLeave = 2,
    Suspended = 3,
    Terminated = 4
}

public enum LeaveRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum PurchaseOrderStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    PartiallyReceived = 4,
    Received = 5,
    Cancelled = 6
}

public enum StockTransactionType
{
    PurchaseReceipt = 1,
    Usage = 2,
    AdjustmentIn = 3,
    AdjustmentOut = 4,
    Return = 5
}

public enum NotificationType
{
    ReservationCreated = 1,
    ReservationCancelled = 2,
    ExpectedArrival = 3,
    ExpectedDeparture = 4,
    HousekeepingTask = 5,
    MaintenanceRequest = 6,
    LowStock = 7,
    SystemAlert = 8
}
