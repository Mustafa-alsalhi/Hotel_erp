using HotelPro.Domain.Common;
using HotelPro.Domain.Enums;

namespace HotelPro.Domain.Entities.Hotel;

public class HotelSettings : BaseEntity
{
    public string HotelName { get; set; } = "HotelPro Grand Hotel";
    public string? LogoUrl { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "USD";
    public string CurrencySymbol { get; set; } = "$";
    public string TimeZone { get; set; } = "UTC";
    public decimal TaxRatePercentage { get; set; } = 15.00m;
    public string InvoicePrefix { get; set; } = "INV";
    public string ReservationPrefix { get; set; } = "RES";
    public TimeOnly DefaultCheckInTime { get; set; } = new(14, 0);
    public TimeOnly DefaultCheckOutTime { get; set; } = new(12, 0);
    public int CancellationWindowHours { get; set; } = 24;
    public bool AutoCreateHousekeepingOnCheckOut { get; set; } = true;
}

public class RoomType : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MaxAdults { get; set; } = 2;
    public int MaxChildren { get; set; } = 1;
    public decimal BasePricePerNight { get; set; }
    public decimal AreaSqm { get; set; }

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class Room : BaseEntity
{
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public int Capacity { get; set; } = 2;
    public decimal BasePrice { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<RoomAmenity> Amenities { get; set; } = new List<RoomAmenity>();
}

public class RoomAmenity : BaseEntity
{
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
}

public class Guest : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Nationality { get; set; }
    public string? NationalIdOrPassport { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Notes { get; set; }
    public bool IsVip { get; set; }

    public ICollection<GuestDocument> Documents { get; set; } = new List<GuestDocument>();
}

public class GuestDocument : BaseEntity
{
    public int GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public string DocumentType { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FilePath { get; set; }
    public DateOnly? ExpiryDate { get; set; }
}
