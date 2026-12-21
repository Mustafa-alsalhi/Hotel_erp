using FluentValidation;
using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.Hotel;

public record HotelSettingsDto(
    int Id,
    string HotelName,
    string? LogoUrl,
    string Address,
    string City,
    string Country,
    string Phone,
    string Email,
    string CurrencyCode,
    string CurrencySymbol,
    string TimeZone,
    decimal TaxRatePercentage,
    string InvoicePrefix,
    string ReservationPrefix,
    TimeOnly DefaultCheckInTime,
    TimeOnly DefaultCheckOutTime,
    int CancellationWindowHours,
    bool AutoCreateHousekeepingOnCheckOut);

public record UpdateHotelSettingsRequest(
    string HotelName,
    string? LogoUrl,
    string Address,
    string City,
    string Country,
    string Phone,
    string Email,
    string CurrencyCode,
    string CurrencySymbol,
    string TimeZone,
    decimal TaxRatePercentage,
    string InvoicePrefix,
    string ReservationPrefix,
    TimeOnly DefaultCheckInTime,
    TimeOnly DefaultCheckOutTime,
    int CancellationWindowHours,
    bool AutoCreateHousekeepingOnCheckOut);

public record RoomTypeDto(
    int Id,
    string Name,
    string Code,
    string? Description,
    int MaxAdults,
    int MaxChildren,
    decimal BasePricePerNight,
    decimal AreaSqm,
    int RoomCount);

public record UpsertRoomTypeRequest(
    string Name,
    string Code,
    string? Description,
    int MaxAdults,
    int MaxChildren,
    decimal BasePricePerNight,
    decimal AreaSqm);

public record RoomDto(
    int Id,
    string RoomNumber,
    int Floor,
    int RoomTypeId,
    string RoomTypeName,
    int Capacity,
    decimal BasePrice,
    RoomStatus Status,
    string? Description,
    string? ImageUrl,
    IReadOnlyList<string> Amenities);

public record CreateRoomRequest(
    string RoomNumber,
    int Floor,
    int RoomTypeId,
    int Capacity,
    decimal BasePrice,
    string? Description,
    string? ImageUrl,
    IReadOnlyList<string>? Amenities);

public record UpdateRoomRequest(
    string RoomNumber,
    int Floor,
    int RoomTypeId,
    int Capacity,
    decimal BasePrice,
    RoomStatus Status,
    string? Description,
    string? ImageUrl,
    IReadOnlyList<string>? Amenities);

public record GuestDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Phone,
    string? Nationality,
    string? NationalIdOrPassport,
    DateOnly? DateOfBirth,
    string? Address,
    string? City,
    string? Country,
    string? Notes,
    bool IsVip,
    int TotalReservations);

public record UpsertGuestRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? Nationality,
    string? NationalIdOrPassport,
    DateOnly? DateOfBirth,
    string? Address,
    string? City,
    string? Country,
    string? Notes,
    bool IsVip);

public interface IHotelSettingsService
{
    Task<HotelSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<HotelSettingsDto> UpdateSettingsAsync(UpdateHotelSettingsRequest request, CancellationToken cancellationToken = default);
}

public interface IRoomService
{
    Task<IReadOnlyList<RoomTypeDto>> GetRoomTypesAsync(CancellationToken cancellationToken = default);
    Task<RoomTypeDto> CreateRoomTypeAsync(UpsertRoomTypeRequest request, CancellationToken cancellationToken = default);
    Task<RoomTypeDto> UpdateRoomTypeAsync(int id, UpsertRoomTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteRoomTypeAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResult<RoomDto>> GetRoomsAsync(PaginationQuery query, int? floor = null, RoomStatus? status = null, int? roomTypeId = null, CancellationToken cancellationToken = default);
    Task<RoomDto> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomDto>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, CancellationToken cancellationToken = default);
    Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default);
    Task<RoomDto> UpdateRoomAsync(int id, UpdateRoomRequest request, CancellationToken cancellationToken = default);
    Task UpdateRoomStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default);
    Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default);
}

public interface IGuestService
{
    Task<PagedResult<GuestDto>> GetGuestsAsync(PaginationQuery query, bool includeSensitive = true, CancellationToken cancellationToken = default);
    Task<GuestDto> GetGuestByIdAsync(int id, bool includeSensitive = true, CancellationToken cancellationToken = default);
    Task<GuestDto> CreateGuestAsync(UpsertGuestRequest request, CancellationToken cancellationToken = default);
    Task<GuestDto> UpdateGuestAsync(int id, UpsertGuestRequest request, CancellationToken cancellationToken = default);
    Task DeleteGuestAsync(int id, CancellationToken cancellationToken = default);
}

public class CreateRoomRequestValidator : AbstractValidator<CreateRoomRequest>
{
    public CreateRoomRequestValidator()
    {
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Floor).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Capacity).GreaterThan(0);
        RuleFor(x => x.BasePrice).GreaterThan(0);
    }
}

public class UpsertGuestRequestValidator : AbstractValidator<UpsertGuestRequest>
{
    public UpsertGuestRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(40);
    }
}
