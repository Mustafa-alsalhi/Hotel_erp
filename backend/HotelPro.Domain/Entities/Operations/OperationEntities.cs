using HotelPro.Domain.Common;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;

namespace HotelPro.Domain.Entities.Operations;

public class CheckIn : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public DateTime CheckedInAt { get; set; } = DateTime.UtcNow;
    public int CheckedInByUserId { get; set; }
    public string? IdVerifiedMethod { get; set; }
    public decimal SecurityDeposit { get; set; }
    public string? Notes { get; set; }
}

public class CheckOut : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public DateTime CheckedOutAt { get; set; } = DateTime.UtcNow;
    public int CheckedOutByUserId { get; set; }
    public decimal FinalSettledAmount { get; set; }
    public string? Notes { get; set; }
}

public class GuestService : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}

public class GuestServiceRequest : BaseEntity
{
    public int GuestServiceId { get; set; }
    public GuestService GuestService { get; set; } = null!;
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int? RoomId { get; set; }
    public Room? Room { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public GuestServiceRequestStatus Status { get; set; } = GuestServiceRequestStatus.Pending;
    public int? AssignedStaffUserId { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public bool AddedToInvoice { get; set; }
    public string? Notes { get; set; }
}

public class HousekeepingTask : BaseEntity
{
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public int? AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public HousekeepingTaskStatus Status { get; set; } = HousekeepingTaskStatus.Pending;
    public DateTime ScheduledFor { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
}

public class MaintenanceRequest : BaseEntity
{
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Open;
    public int? AssignedTechnicianUserId { get; set; }
    public string? AssignedTechnicianName { get; set; }
    public bool RequiresOutOfService { get; set; }
    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ResolutionNotes { get; set; }
}
