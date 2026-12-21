using System.Data;
using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Finance;
using HotelPro.Domain.Entities.Finance;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Finance;

public class BillingService : IBillingService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public BillingService(ApplicationDbContext dbContext, ICurrentUserService currentUser, IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task<PagedResult<InvoiceDto>> GetInvoicesAsync(PaginationQuery query, InvoiceStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Reservation)
            .Include(i => i.Guest)
            .Include(i => i.Items)
            .Include(i => i.Payments).ThenInclude(p => p.Reversal)
            .AsQueryable();

        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(i => i.InvoiceNumber.Contains(term)
                             || i.Reservation.ReservationNumber.Contains(term)
                             || i.Guest.FirstName.Contains(term)
                             || i.Guest.LastName.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(i => i.IssuedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<InvoiceDto>
        {
            Items = items.Select(MapInvoiceToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<InvoiceDto> GetInvoiceByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await _dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Reservation)
            .Include(i => i.Guest)
            .Include(i => i.Items)
            .Include(i => i.Payments).ThenInclude(p => p.Reversal)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("Invoice", id);

        return MapInvoiceToDto(invoice);
    }

    public async Task<InvoiceDto> AddInvoiceItemAsync(int invoiceId, AddInvoiceItemRequest request, CancellationToken cancellationToken = default)
    {
        var invoice = await _dbContext.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", invoiceId);

        if (invoice.Status == InvoiceStatus.Cancelled)
            throw new BusinessRuleException("Cannot add items to a cancelled invoice.");

        var lineTotal = Math.Round((request.Quantity * request.UnitPrice) + request.TaxAmount, 2);
        invoice.Items.Add(new InvoiceItem
        {
            Description = request.Description.Trim(),
            ItemType = request.ItemType.Trim(),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            TaxAmount = request.TaxAmount,
            LineTotal = lineTotal
        });

        invoice.SubTotal += Math.Round(request.Quantity * request.UnitPrice, 2);
        invoice.TaxAmount += request.TaxAmount;
        invoice.TotalAmount += lineTotal;
        if (invoice.Status == InvoiceStatus.Paid && invoice.TotalAmount > invoice.PaidAmount)
            invoice.Status = InvoiceStatus.PartiallyPaid;

        invoice.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetInvoiceByIdAsync(invoice.Id, cancellationToken);
    }

    public async Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Payments
            .AsNoTracking()
            .Include(p => p.Invoice)
            .Include(p => p.Reversal)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(p => p.PaymentNumber.Contains(term) || p.Invoice.InvoiceNumber.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(p => p.PaidAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PaymentDto>
        {
            Items = items.Select(MapPaymentToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<PaymentDto> RecordPaymentAsync(RecordPaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
            throw new BusinessRuleException("Payment amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            throw new BusinessRuleException("IdempotencyKey is required for financial transactions.");

        var key = request.IdempotencyKey.Trim();

        // Idempotency check
        var existingPayment = await _dbContext.Payments
            .AsNoTracking()
            .Include(p => p.Invoice)
            .Include(p => p.Reversal)
            .FirstOrDefaultAsync(p => p.IdempotencyKey == key, cancellationToken);

        if (existingPayment is not null)
        {
            return MapPaymentToDto(existingPayment);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.Id == request.InvoiceId, cancellationToken)
            ?? throw new NotFoundException("Invoice", request.InvoiceId);

        if (invoice.Status == InvoiceStatus.Cancelled)
            throw new BusinessRuleException("Cannot record payment on a cancelled invoice.");

        var remaining = invoice.TotalAmount - invoice.PaidAmount;
        if (request.Amount > remaining)
            throw new BusinessRuleException($"Payment amount ({request.Amount:F2}) exceeds invoice remaining balance ({remaining:F2}).");

        var payment = new Payment
        {
            PaymentNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            InvoiceId = invoice.Id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            PaidAt = DateTime.UtcNow,
            IdempotencyKey = key,
            RecordedByUserId = _currentUser.UserId ?? 0,
            ReferenceNumber = request.ReferenceNumber?.Trim(),
            Notes = request.Notes?.Trim()
        };

        invoice.PaidAmount += request.Amount;
        invoice.Status = invoice.PaidAmount >= invoice.TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        invoice.UpdatedAt = DateTime.UtcNow;

        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _dbContext.RevenueRecords.Add(new RevenueRecord
        {
            RecordDate = DateOnly.FromDateTime(payment.PaidAt),
            Source = "Payment",
            InvoiceId = invoice.Id,
            PaymentId = payment.Id,
            Amount = payment.Amount,
            Notes = $"Payment {payment.PaymentNumber} for {invoice.InvoiceNumber}"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("PaymentRecorded", "Payment", payment.Id.ToString(), newValues: $"{payment.PaymentNumber}: {payment.Amount:F2}", cancellationToken: cancellationToken);

        payment.Invoice = invoice;
        return MapPaymentToDto(payment);
    }

    public async Task<PaymentDto> ReversePaymentAsync(int paymentId, ReversePaymentRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new BusinessRuleException("A reversal reason is required.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var payment = await _dbContext.Payments
            .Include(p => p.Invoice)
            .Include(p => p.Reversal)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException("Payment", paymentId);

        if (payment.IsReversed || payment.Reversal is not null)
            throw new ConflictException("This payment has already been reversed.");

        payment.IsReversed = true;
        var reversal = new PaymentReversal
        {
            PaymentId = payment.Id,
            ReversedAmount = payment.Amount,
            Reason = request.Reason.Trim(),
            ReversedByUserId = _currentUser.UserId ?? 0,
            ReversedByEmail = _currentUser.Email,
            ReversedAt = DateTime.UtcNow
        };

        payment.Reversal = reversal;
        payment.Invoice.PaidAmount = Math.Max(0m, payment.Invoice.PaidAmount - payment.Amount);
        payment.Invoice.Status = payment.Invoice.PaidAmount == 0m ? InvoiceStatus.Issued : InvoiceStatus.PartiallyPaid;
        payment.Invoice.UpdatedAt = DateTime.UtcNow;

        _dbContext.PaymentReversals.Add(reversal);
        _dbContext.RevenueRecords.Add(new RevenueRecord
        {
            RecordDate = DateOnly.FromDateTime(reversal.ReversedAt),
            Source = "PaymentReversal",
            InvoiceId = payment.InvoiceId,
            PaymentId = payment.Id,
            Amount = -payment.Amount,
            Notes = $"Reversal of {payment.PaymentNumber}: {reversal.Reason}"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("PaymentReversed", "Payment", payment.Id.ToString(), oldValues: $"{payment.Amount:F2}", newValues: "Reversed", details: reversal.Reason, cancellationToken: cancellationToken);

        return MapPaymentToDto(payment);
    }

    private static InvoiceDto MapInvoiceToDto(Invoice i) => new(
        i.Id, i.InvoiceNumber, i.ReservationId, i.Reservation?.ReservationNumber ?? string.Empty,
        i.GuestId, i.Guest?.FullName ?? string.Empty, i.IssuedAt, i.DueDate,
        i.SubTotal, i.DiscountAmount, i.TaxAmount, i.TotalAmount, i.PaidAmount, i.BalanceDue, i.Status, i.Notes,
        i.Items.Select(item => new InvoiceItemDto(item.Id, item.Description, item.ItemType, item.Quantity, item.UnitPrice, item.TaxAmount, item.LineTotal)).ToList(),
        i.Payments.Select(MapPaymentToDto).ToList());

    private static PaymentDto MapPaymentToDto(Payment p) => new(
        p.Id, p.PaymentNumber, p.InvoiceId, p.Invoice?.InvoiceNumber ?? string.Empty,
        p.Amount, p.PaymentMethod, p.PaidAt, p.IdempotencyKey, p.ReferenceNumber, p.Notes,
        p.IsReversed, p.Reversal?.Reason, p.Reversal?.ReversedAt);
}

public class FinanceService : IFinanceService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public FinanceService(ApplicationDbContext dbContext, ICurrentUserService currentUser, IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<ExpenseCategoryDto>> GetExpenseCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExpenseCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ExpenseCategoryDto(c.Id, c.Name, c.Description, c.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<ExpenseCategoryDto> CreateExpenseCategoryAsync(UpsertExpenseCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new ExpenseCategory { Name = request.Name.Trim(), Description = request.Description?.Trim(), IsActive = request.IsActive };
        _dbContext.ExpenseCategories.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new ExpenseCategoryDto(entity.Id, entity.Name, entity.Description, entity.IsActive);
    }

    public async Task<PagedResult<ExpenseDto>> GetExpensesAsync(PaginationQuery query, DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Expenses.AsNoTracking().Include(e => e.ExpenseCategory).AsQueryable();
        if (fromDate.HasValue) q = q.Where(e => e.ExpenseDate >= fromDate.Value);
        if (toDate.HasValue) q = q.Where(e => e.ExpenseDate <= toDate.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(e => e.ExpenseDate)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(e => new ExpenseDto(e.Id, e.ExpenseCategoryId, e.ExpenseCategory.Name, e.Title, e.Amount, e.ExpenseDate, e.Description, e.IsApproved, e.ApprovedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ExpenseDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<ExpenseDto> CreateExpenseAsync(UpsertExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var cat = await _dbContext.ExpenseCategories.FirstOrDefaultAsync(c => c.Id == request.ExpenseCategoryId, cancellationToken)
            ?? throw new NotFoundException("ExpenseCategory", request.ExpenseCategoryId);

        var expense = new Expense
        {
            ExpenseCategoryId = cat.Id,
            Title = request.Title.Trim(),
            Amount = request.Amount,
            ExpenseDate = request.ExpenseDate,
            Description = request.Description?.Trim(),
            RecordedByUserId = _currentUser.UserId ?? 0
        };

        _dbContext.Expenses.Add(expense);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("ExpenseCreated", "Expense", expense.Id.ToString(), newValues: $"{expense.Title}: {expense.Amount:F2}", cancellationToken: cancellationToken);

        return new ExpenseDto(expense.Id, expense.ExpenseCategoryId, cat.Name, expense.Title, expense.Amount, expense.ExpenseDate, expense.Description, expense.IsApproved, expense.ApprovedAt);
    }

    public async Task<ExpenseDto> UpdateExpenseAsync(int id, UpsertExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var expense = await _dbContext.Expenses.Include(e => e.ExpenseCategory).FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Expense", id);

        if (expense.IsApproved)
            throw new BusinessRuleException("Approved expenses cannot be modified.");

        expense.ExpenseCategoryId = request.ExpenseCategoryId;
        expense.Title = request.Title.Trim();
        expense.Amount = request.Amount;
        expense.ExpenseDate = request.ExpenseDate;
        expense.Description = request.Description?.Trim();
        expense.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new ExpenseDto(expense.Id, expense.ExpenseCategoryId, expense.ExpenseCategory.Name, expense.Title, expense.Amount, expense.ExpenseDate, expense.Description, expense.IsApproved, expense.ApprovedAt);
    }

    public async Task<ExpenseDto> ApproveExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        var expense = await _dbContext.Expenses.Include(e => e.ExpenseCategory).FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Expense", id);

        expense.IsApproved = true;
        expense.ApprovedByUserId = _currentUser.UserId;
        expense.ApprovedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("ExpenseApproved", "Expense", expense.Id.ToString(), cancellationToken: cancellationToken);

        return new ExpenseDto(expense.Id, expense.ExpenseCategoryId, expense.ExpenseCategory.Name, expense.Title, expense.Amount, expense.ExpenseDate, expense.Description, expense.IsApproved, expense.ApprovedAt);
    }

    public async Task<FinancialSummaryDto> GetFinancialSummaryAsync(DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default)
    {
        var revQuery = _dbContext.RevenueRecords.AsNoTracking().AsQueryable();
        var expQuery = _dbContext.Expenses.AsNoTracking().AsQueryable();

        if (fromDate.HasValue)
        {
            revQuery = revQuery.Where(r => r.RecordDate >= fromDate.Value);
            expQuery = expQuery.Where(e => e.ExpenseDate >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            revQuery = revQuery.Where(r => r.RecordDate <= toDate.Value);
            expQuery = expQuery.Where(e => e.ExpenseDate <= toDate.Value);
        }

        var totalRevenue = await revQuery.SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
        var totalPayments = await _dbContext.Payments.AsNoTracking().Where(p => !p.IsReversed).SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        var totalExpenses = await expQuery.SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var pendingReceivables = await _dbContext.Invoices.AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid)
            .SumAsync(i => (decimal?)(i.TotalAmount - i.PaidAmount), cancellationToken) ?? 0m;

        return new FinancialSummaryDto(totalRevenue, totalPayments, totalExpenses, totalRevenue - totalExpenses, pendingReceivables);
    }
}
