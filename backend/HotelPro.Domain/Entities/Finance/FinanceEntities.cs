using HotelPro.Domain.Common;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;

namespace HotelPro.Domain.Entities.Finance;

public class Invoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateOnly? DueDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceDue => TotalAmount - PaidAmount;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
    public string? Notes { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class InvoiceItem : BaseEntity
{
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public string ItemType { get; set; } = "RoomCharge";
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public int? ReferenceId { get; set; }
}

public class Payment : BaseEntity
{
    public string PaymentNumber { get; set; } = string.Empty;
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    public string IdempotencyKey { get; set; } = string.Empty;
    public int RecordedByUserId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public bool IsReversed { get; set; }

    public PaymentReversal? Reversal { get; set; }
}

public class PaymentReversal : BaseEntity
{
    public int PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public decimal ReversedAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int ReversedByUserId { get; set; }
    public string? ReversedByEmail { get; set; }
    public DateTime ReversedAt { get; set; } = DateTime.UtcNow;
}

public class ExpenseCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Expense : BaseEntity
{
    public int ExpenseCategoryId { get; set; }
    public ExpenseCategory ExpenseCategory { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public string? Description { get; set; }
    public string? ReceiptPath { get; set; }
    public int RecordedByUserId { get; set; }
    public bool IsApproved { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public class RevenueRecord : BaseEntity
{
    public DateOnly RecordDate { get; set; }
    public string Source { get; set; } = "Payment";
    public int? InvoiceId { get; set; }
    public int? PaymentId { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}
