using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.HrInventory;

public record DepartmentDto(int Id, string Name, string Code, string? Description, int EmployeeCount);
public record UpsertDepartmentRequest(string Name, string Code, string? Description);

public record EmployeeDto(
    int Id,
    string EmployeeCode,
    int DepartmentId,
    string DepartmentName,
    string FirstName,
    string LastName,
    string FullName,
    string JobTitle,
    string Email,
    string Phone,
    DateOnly HireDate,
    decimal BaseSalary,
    EmployeeStatus Status);

public record UpsertEmployeeRequest(
    string EmployeeCode,
    int DepartmentId,
    string FirstName,
    string LastName,
    string JobTitle,
    string Email,
    string Phone,
    DateOnly HireDate,
    decimal BaseSalary,
    EmployeeStatus Status);

public record AttendanceRecordDto(int Id, int EmployeeId, string EmployeeName, DateOnly WorkDate, DateTime? ClockIn, DateTime? ClockOut, string Status, string? Notes);
public record RecordAttendanceRequest(int EmployeeId, DateOnly WorkDate, DateTime? ClockIn, DateTime? ClockOut, string Status, string? Notes);

public record LeaveRequestDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    LeaveRequestStatus Status,
    DateTime? ReviewedAt,
    string? ReviewNotes);

public record CreateLeaveRequest(int EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason);
public record ReviewLeaveRequest(bool Approve, string? ReviewNotes);

public record InventoryCategoryDto(int Id, string Name, string? Description, int ItemCount);
public record UpsertInventoryCategoryRequest(string Name, string? Description);

public record InventoryItemDto(
    int Id,
    string Sku,
    string Name,
    int InventoryCategoryId,
    string CategoryName,
    string Unit,
    decimal QuantityOnHand,
    decimal MinimumStockLevel,
    decimal UnitCost,
    bool IsLowStock);

public record CreateInventoryItemRequest(string Sku, string Name, int InventoryCategoryId, string Unit, decimal MinimumStockLevel, decimal UnitCost, decimal InitialQuantity = 0);
public record UpdateInventoryItemRequest(string Name, int InventoryCategoryId, string Unit, decimal MinimumStockLevel, decimal UnitCost);

public record StockTransactionDto(
    int Id,
    int InventoryItemId,
    string ItemName,
    string Sku,
    StockTransactionType TransactionType,
    decimal Quantity,
    decimal QuantityBefore,
    decimal QuantityAfter,
    string? Reference,
    string? Notes,
    DateTime TransactionDate);

public record RecordStockTransactionRequest(int InventoryItemId, StockTransactionType TransactionType, decimal Quantity, string? Reference, string? Notes);

public record SupplierDto(int Id, string Name, string? ContactPerson, string Email, string Phone, string? Address, bool IsActive);
public record UpsertSupplierRequest(string Name, string? ContactPerson, string Email, string Phone, string? Address, bool IsActive);

public record PurchaseOrderItemDto(int Id, int InventoryItemId, string ItemName, decimal QuantityOrdered, decimal QuantityReceived, decimal UnitPrice, decimal LineTotal);
public record PurchaseOrderDto(
    int Id,
    string OrderNumber,
    int SupplierId,
    string SupplierName,
    DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate,
    PurchaseOrderStatus Status,
    decimal TotalAmount,
    string? Notes,
    DateTime? ReceivedAt,
    IReadOnlyList<PurchaseOrderItemDto> Items);

public record CreatePurchaseOrderItemRequest(int InventoryItemId, decimal QuantityOrdered, decimal UnitPrice);
public record CreatePurchaseOrderRequest(int SupplierId, DateOnly OrderDate, DateOnly? ExpectedDeliveryDate, string? Notes, IReadOnlyList<CreatePurchaseOrderItemRequest> Items);

public interface IHrService
{
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<EmployeeDto>> GetEmployeesAsync(PaginationQuery query, int? departmentId = null, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateEmployeeAsync(UpsertEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateEmployeeAsync(int id, UpsertEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<AttendanceRecordDto>> GetAttendanceAsync(PaginationQuery query, DateOnly? workDate = null, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> RecordAttendanceAsync(RecordAttendanceRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<LeaveRequestDto>> GetLeaveRequestsAsync(PaginationQuery query, LeaveRequestStatus? status = null, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CreateLeaveRequestAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> ReviewLeaveRequestAsync(int id, ReviewLeaveRequest request, CancellationToken cancellationToken = default);
}

public interface IInventoryProcurementService
{
    Task<IReadOnlyList<InventoryCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<InventoryCategoryDto> CreateCategoryAsync(UpsertInventoryCategoryRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<InventoryItemDto>> GetItemsAsync(PaginationQuery query, bool lowStockOnly = false, CancellationToken cancellationToken = default);
    Task<InventoryItemDto> CreateItemAsync(CreateInventoryItemRequest request, CancellationToken cancellationToken = default);
    Task<InventoryItemDto> UpdateItemAsync(int id, UpdateInventoryItemRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<StockTransactionDto>> GetStockTransactionsAsync(PaginationQuery query, int? inventoryItemId = null, CancellationToken cancellationToken = default);
    Task<StockTransactionDto> RecordStockTransactionAsync(RecordStockTransactionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateSupplierAsync(UpsertSupplierRequest request, CancellationToken cancellationToken = default);
    Task<SupplierDto> UpdateSupplierAsync(int id, UpsertSupplierRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<PurchaseOrderDto>> GetPurchaseOrdersAsync(PaginationQuery query, PurchaseOrderStatus? status = null, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> ReceivePurchaseOrderAsync(int id, CancellationToken cancellationToken = default);
}
