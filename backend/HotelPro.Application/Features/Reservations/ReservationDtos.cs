using FluentValidation;
using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.Reservations;

public record RatePlanDto(
    int Id,
    string Name,
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal WeekendMultiplier,
    int? MinNightsForLongStay,
    decimal LongStayDiscountPercentage,
    bool IsActive);

public record UpsertRatePlanRequest(
    string Name,
    string Code,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal WeekendMultiplier,
    int? MinNightsForLongStay,
    decimal LongStayDiscountPercentage,
    bool IsActive);

public record SeasonalRateDto(
    int Id,
    string Name,
    int? RoomTypeId,
    string? RoomTypeName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Multiplier,
    decimal? FixedOverridePrice,
    bool IsActive);

public record UpsertSeasonalRateRequest(
    string Name,
    int? RoomTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal Multiplier,
    decimal? FixedOverridePrice,
    bool IsActive);

public record PriceQuoteRequest(
    IReadOnlyList<int> RoomIds,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int? RatePlanId);

public record DailyRateBreakdownDto(
    int RoomId,
    string RoomNumber,
    DateOnly StayDate,
    decimal BaseRate,
    decimal AppliedMultiplier,
    decimal DiscountAmount,
    decimal FinalNightlyRate);

public record PriceQuoteDto(
    int Nights,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxPercentage,
    decimal TaxAmount,
    decimal TotalAmount,
    IReadOnlyList<DailyRateBreakdownDto> DailyBreakdown);

public record ReservationRoomDto(
    int RoomId,
    string RoomNumber,
    int RoomTypeId,
    string RoomTypeName,
    decimal NightlyBasePrice,
    decimal TotalRoomAmount);

public record ReservationStatusHistoryDto(
    ReservationStatus FromStatus,
    ReservationStatus ToStatus,
    string? ChangedByEmail,
    string? Reason,
    DateTime ChangedAt);

public record ReservationDto(
    int Id,
    string ReservationNumber,
    int PrimaryGuestId,
    string PrimaryGuestName,
    string PrimaryGuestEmail,
    string PrimaryGuestPhone,
    int? RatePlanId,
    string? RatePlanName,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Nights,
    int Adults,
    int Children,
    ReservationStatus Status,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    string? Notes,
    string? CancellationReason,
    DateTime CreatedAt,
    IReadOnlyList<ReservationRoomDto> Rooms,
    IReadOnlyList<ReservationStatusHistoryDto> StatusHistories);

public record CreateReservationRequest(
    int PrimaryGuestId,
    IReadOnlyList<int> RoomIds,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Adults,
    int Children,
    int? RatePlanId,
    string? Notes,
    IReadOnlyList<int>? AdditionalGuestIds);

public record UpdateReservationRequest(
    IReadOnlyList<int> RoomIds,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Adults,
    int Children,
    int? RatePlanId,
    string? Notes);

public record CancelReservationRequest(string Reason);

public record CalendarBookingDto(
    int ReservationId,
    string ReservationNumber,
    int RoomId,
    string RoomNumber,
    string GuestName,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    ReservationStatus Status);

public interface IPricingService
{
    Task<IReadOnlyList<RatePlanDto>> GetRatePlansAsync(CancellationToken cancellationToken = default);
    Task<RatePlanDto> CreateRatePlanAsync(UpsertRatePlanRequest request, CancellationToken cancellationToken = default);
    Task<RatePlanDto> UpdateRatePlanAsync(int id, UpsertRatePlanRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeasonalRateDto>> GetSeasonalRatesAsync(CancellationToken cancellationToken = default);
    Task<SeasonalRateDto> CreateSeasonalRateAsync(UpsertSeasonalRateRequest request, CancellationToken cancellationToken = default);
    Task<SeasonalRateDto> UpdateSeasonalRateAsync(int id, UpsertSeasonalRateRequest request, CancellationToken cancellationToken = default);

    Task<PriceQuoteDto> CalculateQuoteAsync(PriceQuoteRequest request, CancellationToken cancellationToken = default);
}

public interface IReservationService
{
    Task<PagedResult<ReservationDto>> GetReservationsAsync(PaginationQuery query, ReservationStatus? status = null, DateOnly? fromDate = null, DateOnly? toDate = null, CancellationToken cancellationToken = default);
    Task<ReservationDto> GetReservationByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken cancellationToken = default);
    Task<ReservationDto> UpdateReservationAsync(int id, UpdateReservationRequest request, CancellationToken cancellationToken = default);
    Task<ReservationDto> ConfirmReservationAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CancelReservationAsync(int id, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CalendarBookingDto>> GetCalendarBookingsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}

public class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationRequestValidator()
    {
        RuleFor(x => x.PrimaryGuestId).GreaterThan(0);
        RuleFor(x => x.RoomIds).NotEmpty();
        RuleFor(x => x.CheckOutDate).GreaterThan(x => x.CheckInDate)
            .WithMessage("Check-out date must be after check-in date.");
        RuleFor(x => x.Adults).GreaterThan(0);
        RuleFor(x => x.Children).GreaterThanOrEqualTo(0);
    }
}
