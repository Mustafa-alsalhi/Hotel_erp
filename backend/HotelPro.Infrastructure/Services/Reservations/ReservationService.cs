using System.Data;
using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Reservations;
using HotelPro.Domain.Entities.Finance;
using HotelPro.Domain.Entities.Notifications;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Reservations;

public class ReservationService : IReservationService
{
    private static readonly ReservationStatus[] ActiveStatuses =
    [
        ReservationStatus.Pending,
        ReservationStatus.Confirmed,
        ReservationStatus.CheckedIn
    ];

    private readonly ApplicationDbContext _dbContext;
    private readonly IPricingService _pricingService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public ReservationService(
        ApplicationDbContext dbContext,
        IPricingService pricingService,
        ICurrentUserService currentUser,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _pricingService = pricingService;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task<PagedResult<ReservationDto>> GetReservationsAsync(
        PaginationQuery query,
        ReservationStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.PrimaryGuest)
            .Include(r => r.RatePlan)
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.Room)
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.RoomType)
            .Include(r => r.StatusHistories)
            .AsQueryable();

        if (status.HasValue) q = q.Where(r => r.Status == status.Value);
        if (fromDate.HasValue) q = q.Where(r => r.CheckOutDate >= fromDate.Value);
        if (toDate.HasValue) q = q.Where(r => r.CheckInDate <= toDate.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(r => r.ReservationNumber.Contains(term)
                             || r.PrimaryGuest.FirstName.Contains(term)
                             || r.PrimaryGuest.LastName.Contains(term)
                             || r.PrimaryGuest.Phone.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReservationDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<ReservationDto> GetReservationByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.PrimaryGuest)
            .Include(r => r.RatePlan)
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.Room)
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.RoomType)
            .Include(r => r.StatusHistories)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Reservation", id);

        return MapToDto(reservation);
    }

    public async Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CheckOutDate <= request.CheckInDate)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        var distinctRoomIds = request.RoomIds.Distinct().ToList();
        if (distinctRoomIds.Count == 0)
            throw new BusinessRuleException("At least one room must be selected.");

        var guestExists = await _dbContext.Guests.AnyAsync(g => g.Id == request.PrimaryGuestId, cancellationToken);
        if (!guestExists)
            throw new NotFoundException("Guest", request.PrimaryGuestId);

        // Calculate locked-in quote before opening the serializable transaction
        var quote = await _pricingService.CalculateQuoteAsync(
            new PriceQuoteRequest(distinctRoomIds, request.CheckInDate, request.CheckOutDate, request.RatePlanId),
            cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        // Re-verify rooms & check for overlapping reservations inside Serializable transaction
        var rooms = await _dbContext.Rooms
            .Include(r => r.RoomType)
            .Where(r => distinctRoomIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (rooms.Count != distinctRoomIds.Count)
            throw new NotFoundException("One or more requested rooms were not found.");

        var unavailableStatusRooms = rooms.Where(r => r.Status == RoomStatus.OutOfService || r.Status == RoomStatus.Maintenance).ToList();
        if (unavailableStatusRooms.Count > 0)
        {
            var nums = string.Join(", ", unavailableStatusRooms.Select(r => r.RoomNumber));
            throw new ConflictException($"Room(s) {nums} are currently unavailable due to maintenance or out-of-service status.");
        }

        var overlappingRoomNumbers = await _dbContext.ReservationRooms
            .Where(rr => distinctRoomIds.Contains(rr.RoomId)
                         && ActiveStatuses.Contains(rr.Reservation.Status)
                         && rr.Reservation.CheckInDate < request.CheckOutDate
                         && rr.Reservation.CheckOutDate > request.CheckInDate)
            .Select(rr => rr.Room.RoomNumber)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (overlappingRoomNumbers.Count > 0)
        {
            throw new ConflictException($"Double-booking prevented: Room(s) {string.Join(", ", overlappingRoomNumbers)} are already reserved for the selected dates.");
        }

        var settings = await _dbContext.HotelSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var prefix = settings?.ReservationPrefix ?? "RES";
        var invPrefix = settings?.InvoicePrefix ?? "INV";
        var reservationNumber = $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var reservation = new Reservation
        {
            ReservationNumber = reservationNumber,
            PrimaryGuestId = request.PrimaryGuestId,
            RatePlanId = request.RatePlanId,
            CheckInDate = request.CheckInDate,
            CheckOutDate = request.CheckOutDate,
            Adults = request.Adults,
            Children = request.Children,
            Status = ReservationStatus.Confirmed,
            SubTotal = quote.SubTotal,
            DiscountAmount = quote.DiscountAmount,
            TaxAmount = quote.TaxAmount,
            TotalAmount = quote.TotalAmount,
            Notes = request.Notes?.Trim()
        };

        foreach (var room in rooms)
        {
            var roomTotal = quote.DailyBreakdown.Where(d => d.RoomId == room.Id).Sum(d => d.FinalNightlyRate);
            reservation.ReservationRooms.Add(new ReservationRoom
            {
                RoomId = room.Id,
                RoomTypeId = room.RoomTypeId,
                NightlyBasePrice = room.BasePrice,
                TotalRoomAmount = roomTotal
            });

            if (request.CheckInDate <= DateOnly.FromDateTime(DateTime.UtcNow) && room.Status == RoomStatus.Available)
            {
                room.Status = RoomStatus.Reserved;
            }
        }

        foreach (var day in quote.DailyBreakdown)
        {
            reservation.DailyRates.Add(new DailyReservationRate
            {
                RoomId = day.RoomId,
                StayDate = day.StayDate,
                BaseRate = day.BaseRate,
                AppliedMultiplier = day.AppliedMultiplier,
                DiscountAmount = day.DiscountAmount,
                FinalNightlyRate = day.FinalNightlyRate
            });
        }

        reservation.ReservationGuests.Add(new ReservationGuest { GuestId = request.PrimaryGuestId, IsPrimary = true });
        if (request.AdditionalGuestIds is not null)
        {
            foreach (var gId in request.AdditionalGuestIds.Where(id => id != request.PrimaryGuestId).Distinct())
            {
                reservation.ReservationGuests.Add(new ReservationGuest { GuestId = gId, IsPrimary = false });
            }
        }

        reservation.StatusHistories.Add(new ReservationStatusHistory
        {
            FromStatus = ReservationStatus.Pending,
            ToStatus = ReservationStatus.Confirmed,
            ChangedByUserId = _currentUser.UserId,
            ChangedByEmail = _currentUser.Email,
            Reason = "Initial reservation confirmed"
        });

        _dbContext.Reservations.Add(reservation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Create corresponding Issued Invoice
        var invoice = new Invoice
        {
            InvoiceNumber = $"{invPrefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            ReservationId = reservation.Id,
            GuestId = reservation.PrimaryGuestId,
            IssuedAt = DateTime.UtcNow,
            DueDate = reservation.CheckOutDate,
            SubTotal = reservation.SubTotal,
            DiscountAmount = reservation.DiscountAmount,
            TaxAmount = reservation.TaxAmount,
            TotalAmount = reservation.TotalAmount,
            PaidAmount = 0m,
            Status = InvoiceStatus.Issued
        };

        foreach (var rr in reservation.ReservationRooms)
        {
            var room = rooms.First(r => r.Id == rr.RoomId);
            invoice.Items.Add(new InvoiceItem
            {
                Description = $"Room {room.RoomNumber} ({room.RoomType.Name}) - {quote.Nights} night(s)",
                ItemType = "RoomCharge",
                Quantity = quote.Nights,
                UnitPrice = quote.Nights > 0 ? Math.Round(rr.TotalRoomAmount / quote.Nights, 2) : rr.TotalRoomAmount,
                TaxAmount = 0m,
                LineTotal = rr.TotalRoomAmount,
                ReferenceId = rr.RoomId
            });
        }

        _dbContext.Invoices.Add(invoice);
        _dbContext.Notifications.Add(new Notification
        {
            Type = NotificationType.ReservationCreated,
            Title = "New Reservation Created",
            Message = $"Reservation {reservation.ReservationNumber} for {request.CheckInDate:yyyy-MM-dd} to {request.CheckOutDate:yyyy-MM-dd} has been confirmed.",
            LinkUrl = $"/reservations/{reservation.Id}"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("ReservationCreated", "Reservation", reservation.Id.ToString(), newValues: reservation.ReservationNumber, cancellationToken: cancellationToken);

        return await GetReservationByIdAsync(reservation.Id, cancellationToken);
    }

    public async Task<ReservationDto> UpdateReservationAsync(int id, UpdateReservationRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CheckOutDate <= request.CheckInDate)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        var distinctRoomIds = request.RoomIds.Distinct().ToList();
        var quote = await _pricingService.CalculateQuoteAsync(
            new PriceQuoteRequest(distinctRoomIds, request.CheckInDate, request.CheckOutDate, request.RatePlanId),
            cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var reservation = await _dbContext.Reservations
            .Include(r => r.ReservationRooms)
            .Include(r => r.DailyRates)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Reservation", id);

        if (reservation.Status is ReservationStatus.CheckedOut or ReservationStatus.Cancelled or ReservationStatus.NoShow)
            throw new BusinessRuleException($"Cannot modify a reservation in '{reservation.Status}' status.");

        var overlappingRoomNumbers = await _dbContext.ReservationRooms
            .Where(rr => rr.ReservationId != id
                         && distinctRoomIds.Contains(rr.RoomId)
                         && ActiveStatuses.Contains(rr.Reservation.Status)
                         && rr.Reservation.CheckInDate < request.CheckOutDate
                         && rr.Reservation.CheckOutDate > request.CheckInDate)
            .Select(rr => rr.Room.RoomNumber)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (overlappingRoomNumbers.Count > 0)
            throw new ConflictException($"Double-booking prevented: Room(s) {string.Join(", ", overlappingRoomNumbers)} are already reserved for the selected dates.");

        var rooms = await _dbContext.Rooms.Where(r => distinctRoomIds.Contains(r.Id)).ToListAsync(cancellationToken);

        _dbContext.ReservationRooms.RemoveRange(reservation.ReservationRooms);
        _dbContext.DailyReservationRates.RemoveRange(reservation.DailyRates);
        reservation.ReservationRooms.Clear();
        reservation.DailyRates.Clear();

        foreach (var room in rooms)
        {
            var roomTotal = quote.DailyBreakdown.Where(d => d.RoomId == room.Id).Sum(d => d.FinalNightlyRate);
            reservation.ReservationRooms.Add(new ReservationRoom
            {
                ReservationId = reservation.Id,
                RoomId = room.Id,
                RoomTypeId = room.RoomTypeId,
                NightlyBasePrice = room.BasePrice,
                TotalRoomAmount = roomTotal
            });
        }

        foreach (var day in quote.DailyBreakdown)
        {
            reservation.DailyRates.Add(new DailyReservationRate
            {
                ReservationId = reservation.Id,
                RoomId = day.RoomId,
                StayDate = day.StayDate,
                BaseRate = day.BaseRate,
                AppliedMultiplier = day.AppliedMultiplier,
                DiscountAmount = day.DiscountAmount,
                FinalNightlyRate = day.FinalNightlyRate
            });
        }

        reservation.CheckInDate = request.CheckInDate;
        reservation.CheckOutDate = request.CheckOutDate;
        reservation.Adults = request.Adults;
        reservation.Children = request.Children;
        reservation.RatePlanId = request.RatePlanId;
        reservation.SubTotal = quote.SubTotal;
        reservation.DiscountAmount = quote.DiscountAmount;
        reservation.TaxAmount = quote.TaxAmount;
        reservation.TotalAmount = quote.TotalAmount;
        reservation.Notes = request.Notes?.Trim();
        reservation.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("ReservationUpdated", "Reservation", reservation.Id.ToString(), newValues: reservation.ReservationNumber, cancellationToken: cancellationToken);
        return await GetReservationByIdAsync(reservation.Id, cancellationToken);
    }

    public async Task<ReservationDto> ConfirmReservationAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await _dbContext.Reservations.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Reservation", id);

        if (reservation.Status != ReservationStatus.Pending)
            throw new BusinessRuleException("Only pending reservations can be confirmed.");

        reservation.Status = ReservationStatus.Confirmed;
        reservation.UpdatedAt = DateTime.UtcNow;
        reservation.StatusHistories.Add(new ReservationStatusHistory
        {
            FromStatus = ReservationStatus.Pending,
            ToStatus = ReservationStatus.Confirmed,
            ChangedByUserId = _currentUser.UserId,
            ChangedByEmail = _currentUser.Email,
            Reason = "Reservation confirmed"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetReservationByIdAsync(id, cancellationToken);
    }

    public async Task<ReservationDto> CancelReservationAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        var reservation = await _dbContext.Reservations
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.Room)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Reservation", id);

        if (reservation.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut or ReservationStatus.Cancelled)
            throw new BusinessRuleException($"Cannot cancel a reservation in '{reservation.Status}' status.");

        var oldStatus = reservation.Status;
        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancellationReason = reason.Trim();
        reservation.UpdatedAt = DateTime.UtcNow;

        foreach (var rr in reservation.ReservationRooms)
        {
            if (rr.Room.Status == RoomStatus.Reserved)
            {
                rr.Room.Status = RoomStatus.Available;
            }
        }

        reservation.StatusHistories.Add(new ReservationStatusHistory
        {
            FromStatus = oldStatus,
            ToStatus = ReservationStatus.Cancelled,
            ChangedByUserId = _currentUser.UserId,
            ChangedByEmail = _currentUser.Email,
            Reason = reason.Trim()
        });

        _dbContext.Notifications.Add(new Notification
        {
            Type = NotificationType.ReservationCancelled,
            Title = "Reservation Cancelled",
            Message = $"Reservation {reservation.ReservationNumber} was cancelled. Reason: {reason}",
            LinkUrl = $"/reservations/{reservation.Id}"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("ReservationCancelled", "Reservation", reservation.Id.ToString(), oldValues: oldStatus.ToString(), newValues: ReservationStatus.Cancelled.ToString(), details: reason, cancellationToken: cancellationToken);

        return await GetReservationByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<CalendarBookingDto>> GetCalendarBookingsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ReservationRooms
            .AsNoTracking()
            .Where(rr => rr.Reservation.Status != ReservationStatus.Cancelled
                         && rr.Reservation.CheckInDate <= endDate
                         && rr.Reservation.CheckOutDate >= startDate)
            .Select(rr => new CalendarBookingDto(
                rr.ReservationId,
                rr.Reservation.ReservationNumber,
                rr.RoomId,
                rr.Room.RoomNumber,
                rr.Reservation.PrimaryGuest.FirstName + " " + rr.Reservation.PrimaryGuest.LastName,
                rr.Reservation.CheckInDate,
                rr.Reservation.CheckOutDate,
                rr.Reservation.Status))
            .OrderBy(b => b.CheckInDate)
            .ToListAsync(cancellationToken);
    }

    private static ReservationDto MapToDto(Reservation r) => new(
        r.Id,
        r.ReservationNumber,
        r.PrimaryGuestId,
        r.PrimaryGuest?.FullName ?? string.Empty,
        r.PrimaryGuest?.Email ?? string.Empty,
        r.PrimaryGuest?.Phone ?? string.Empty,
        r.RatePlanId,
        r.RatePlan?.Name,
        r.CheckInDate,
        r.CheckOutDate,
        r.CheckOutDate.DayNumber - r.CheckInDate.DayNumber,
        r.Adults,
        r.Children,
        r.Status,
        r.SubTotal,
        r.DiscountAmount,
        r.TaxAmount,
        r.TotalAmount,
        r.Notes,
        r.CancellationReason,
        r.CreatedAt,
        r.ReservationRooms.Select(rr => new ReservationRoomDto(
            rr.RoomId,
            rr.Room?.RoomNumber ?? string.Empty,
            rr.RoomTypeId,
            rr.RoomType?.Name ?? string.Empty,
            rr.NightlyBasePrice,
            rr.TotalRoomAmount)).ToList(),
        r.StatusHistories.OrderByDescending(h => h.ChangedAt).Select(h => new ReservationStatusHistoryDto(
            h.FromStatus, h.ToStatus, h.ChangedByEmail, h.Reason, h.ChangedAt)).ToList());
}
