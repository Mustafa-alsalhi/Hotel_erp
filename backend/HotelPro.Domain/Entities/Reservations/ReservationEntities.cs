using HotelPro.Domain.Common;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Enums;

namespace HotelPro.Domain.Entities.Reservations;

public class RatePlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; set; }
    public decimal WeekendMultiplier { get; set; } = 1.00m;
    public int? MinNightsForLongStay { get; set; }
    public decimal LongStayDiscountPercentage { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SeasonalRate : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public int? RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Multiplier { get; set; } = 1.00m;
    public decimal? FixedOverridePrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Reservation : BaseEntity
{
    public string ReservationNumber { get; set; } = string.Empty;
    public int PrimaryGuestId { get; set; }
    public Guest PrimaryGuest { get; set; } = null!;
    public int? RatePlanId { get; set; }
    public RatePlan? RatePlan { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<ReservationRoom> ReservationRooms { get; set; } = new List<ReservationRoom>();
    public ICollection<ReservationGuest> ReservationGuests { get; set; } = new List<ReservationGuest>();
    public ICollection<ReservationStatusHistory> StatusHistories { get; set; } = new List<ReservationStatusHistory>();
    public ICollection<DailyReservationRate> DailyRates { get; set; } = new List<DailyReservationRate>();
}

public class ReservationRoom : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public decimal NightlyBasePrice { get; set; }
    public decimal TotalRoomAmount { get; set; }
}

public class ReservationGuest : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public bool IsPrimary { get; set; }
}

public class ReservationStatusHistory : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public ReservationStatus FromStatus { get; set; }
    public ReservationStatus ToStatus { get; set; }
    public int? ChangedByUserId { get; set; }
    public string? ChangedByEmail { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public class DailyReservationRate : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public DateOnly StayDate { get; set; }
    public decimal BaseRate { get; set; }
    public decimal AppliedMultiplier { get; set; } = 1.00m;
    public decimal DiscountAmount { get; set; }
    public decimal FinalNightlyRate { get; set; }
}
