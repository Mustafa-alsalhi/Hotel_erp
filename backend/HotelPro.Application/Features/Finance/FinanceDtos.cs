using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.Finance;

public record InvoiceItemDto(
    int Id,
    string Description,
    string ItemType,
    int Quantity,
    decimal UnitPrice,
    decimal TaxAmount,
    decimal LineTotal);

public record PaymentDto(
    int Id,
    string PaymentNumber,
    int InvoiceId,
    string InvoiceNumber,
    decimal Amount,
    PaymentMethod PaymentMethod,
    DateTime PaidAt,
    string IdempotencyKey,
    string? ReferenceNumber,
    string? Notes,
    bool IsReversed,
    string? ReversalReason,
    DateTime? ReversedAt);

public record InvoiceDto(
    int Id,
    string InvoiceNumber,
    int ReservationId,
    string ReservationNumber,
    int GuestId,
    string GuestName,
    DateTime IssuedAt,
    DateOnly? DueDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceDue,
    InvoiceStatus Status,
    string? Notes,
    IReadOnlyList<InvoiceItemDto> Items,
    IReadOnlyList<PaymentDto> Payments);

public record AddInvoiceItemRequest(string Description, string ItemType, int Quantity, decimal UnitPrice, decimal TaxAmount);

public record RecordPaymentRequest(int InvoiceId, decimal Amount, PaymentMethod PaymentMethod, string IdempotencyKey, string? ReferenceNumber, string? Notes);

public record ReversePaymentRequest(string Reason);

public record ExpenseCategoryDto(int Id, string Name, string? Description, bool IsActive);

public record UpsertExpenseCategoryRequest(string Name, string? Description, bool IsActive);

public record ExpenseDto(
    int Id,
    int ExpenseCategoryId,
    string CategoryName,
    string Title,
    decimal Amount,
    DateOnly ExpenseDate,
    string? Description,
    bool IsApproved,
    DateTime? ApprovedAt);

public record UpsertExpenseRequest(int ExpenseCategoryId, string Title, decimal Amount, DateOnly ExpenseDate, string? Description);

public record FinancialSummaryDto(decimal TotalRevenue, decimal TotalPayments, decimal TotalExpenses, decimal NetRevenue, decimal PendingReceivables);

public interface IBillingService
{
    Task<PagedResult<InvoiceDto>> GetInvoicesAsync(PaginationQuery query, InvoiceStatus? status = null, CancellationToken cancellationToken = default);
    Task<InvoiceDto> GetInvoiceByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<InvoiceDto> AddInvoiceItemAsync(int invoiceId, AddInvoiceItemRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    Task<PaymentDto> RecordPaymentAsync(RecordPaymentRequest request, CancellationToken cancellationToken = default);
    Task<PaymentDto> ReversePaymentAsync(int paymentId, ReversePaymentRequest request, CancellationToken cancellationToken = default);
}

public interface IFinanceService
{
    Task<IReadOnlyList<ExpenseCategoryDto>> GetExpenseCategoriesAsync(CancellationToken cancellationToken = default);
    Task<ExpenseCategoryDto> CreateExpenseCategoryAsync(UpsertExpenseCategoryRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ExpenseDto>> GetExpensesAsync(PaginationQuery query, DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default);
    Task<ExpenseDto> CreateExpenseAsync(UpsertExpenseRequest request, CancellationToken cancellationToken = default);
    Task<ExpenseDto> UpdateExpenseAsync(int id, UpsertExpenseRequest request, CancellationToken cancellationToken = default);
    Task<ExpenseDto> ApproveExpenseAsync(int id, CancellationToken cancellationToken = default);
    Task<FinancialSummaryDto> GetFinancialSummaryAsync(DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default);
}
