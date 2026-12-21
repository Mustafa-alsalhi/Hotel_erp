using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Hotel;

public class RoomService : IRoomService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public RoomService(ApplicationDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<RoomTypeDto>> GetRoomTypesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.RoomTypes
            .AsNoTracking()
            .OrderBy(rt => rt.BasePricePerNight)
            .Select(rt => new RoomTypeDto(
                rt.Id,
                rt.Name,
                rt.Code,
                rt.Description,
                rt.MaxAdults,
                rt.MaxChildren,
                rt.BasePricePerNight,
                rt.AreaSqm,
                rt.Rooms.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<RoomTypeDto> CreateRoomTypeAsync(UpsertRoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.RoomTypes.AnyAsync(rt => rt.Code == code, cancellationToken))
            throw new ConflictException($"Room type code '{code}' already exists.");

        var entity = new RoomType
        {
            Name = request.Name.Trim(),
            Code = code,
            Description = request.Description?.Trim(),
            MaxAdults = request.MaxAdults,
            MaxChildren = request.MaxChildren,
            BasePricePerNight = request.BasePricePerNight,
            AreaSqm = request.AreaSqm
        };

        _dbContext.RoomTypes.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new RoomTypeDto(entity.Id, entity.Name, entity.Code, entity.Description, entity.MaxAdults, entity.MaxChildren, entity.BasePricePerNight, entity.AreaSqm, 0);
    }

    public async Task<RoomTypeDto> UpdateRoomTypeAsync(int id, UpsertRoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.RoomTypes.Include(rt => rt.Rooms).FirstOrDefaultAsync(rt => rt.Id == id, cancellationToken)
            ?? throw new NotFoundException("RoomType", id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.RoomTypes.AnyAsync(rt => rt.Code == code && rt.Id != id, cancellationToken))
            throw new ConflictException($"Room type code '{code}' already exists.");

        entity.Name = request.Name.Trim();
        entity.Code = code;
        entity.Description = request.Description?.Trim();
        entity.MaxAdults = request.MaxAdults;
        entity.MaxChildren = request.MaxChildren;
        entity.BasePricePerNight = request.BasePricePerNight;
        entity.AreaSqm = request.AreaSqm;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new RoomTypeDto(entity.Id, entity.Name, entity.Code, entity.Description, entity.MaxAdults, entity.MaxChildren, entity.BasePricePerNight, entity.AreaSqm, entity.Rooms.Count);
    }

    public async Task DeleteRoomTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.RoomTypes.Include(rt => rt.Rooms).FirstOrDefaultAsync(rt => rt.Id == id, cancellationToken)
            ?? throw new NotFoundException("RoomType", id);

        if (entity.Rooms.Count > 0)
            throw new BusinessRuleException("Cannot delete a room type that has assigned rooms.");

        _dbContext.RoomTypes.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<RoomDto>> GetRoomsAsync(PaginationQuery query, int? floor = null, RoomStatus? status = null, int? roomTypeId = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Include(r => r.Amenities)
            .AsQueryable();

        if (floor.HasValue) q = q.Where(r => r.Floor == floor.Value);
        if (status.HasValue) q = q.Where(r => r.Status == status.Value);
        if (roomTypeId.HasValue) q = q.Where(r => r.RoomTypeId == roomTypeId.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(r => r.RoomNumber.Contains(term) || r.RoomType.Name.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var rooms = await q
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RoomDto>
        {
            Items = rooms.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<RoomDto> GetRoomByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Include(r => r.Amenities)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room", id);

        return MapToDto(room);
    }

    public async Task<IReadOnlyList<RoomDto>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, CancellationToken cancellationToken = default)
    {
        if (checkOut <= checkIn)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        var activeStatuses = new[] { ReservationStatus.Pending, ReservationStatus.Confirmed, ReservationStatus.CheckedIn };

        var occupiedRoomIds = await _dbContext.ReservationRooms
            .AsNoTracking()
            .Where(rr => activeStatuses.Contains(rr.Reservation.Status)
                         && rr.Reservation.CheckInDate < checkOut
                         && rr.Reservation.CheckOutDate > checkIn)
            .Select(rr => rr.RoomId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var q = _dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Include(r => r.Amenities)
            .Where(r => r.Status != RoomStatus.OutOfService
                        && r.Status != RoomStatus.Maintenance
                        && !occupiedRoomIds.Contains(r.Id));

        if (roomTypeId.HasValue)
            q = q.Where(r => r.RoomTypeId == roomTypeId.Value);

        var rooms = await q.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync(cancellationToken);
        return rooms.Select(MapToDto).ToList();
    }

    public async Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
    {
        var roomNumber = request.RoomNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Rooms.AnyAsync(r => r.RoomNumber == roomNumber, cancellationToken))
            throw new ConflictException($"Room number '{roomNumber}' already exists.");

        var roomType = await _dbContext.RoomTypes.FindAsync([request.RoomTypeId], cancellationToken)
            ?? throw new NotFoundException("RoomType", request.RoomTypeId);

        var room = new Room
        {
            RoomNumber = roomNumber,
            Floor = request.Floor,
            RoomTypeId = request.RoomTypeId,
            Capacity = request.Capacity,
            BasePrice = request.BasePrice,
            Status = RoomStatus.Available,
            Description = request.Description?.Trim(),
            ImageUrl = request.ImageUrl?.Trim()
        };

        if (request.Amenities is not null)
        {
            foreach (var amenity in request.Amenities.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct())
            {
                room.Amenities.Add(new RoomAmenity { Name = amenity.Trim() });
            }
        }

        _dbContext.Rooms.Add(room);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("RoomCreated", "Room", room.Id.ToString(), newValues: room.RoomNumber, cancellationToken: cancellationToken);

        room.RoomType = roomType;
        return MapToDto(room);
    }

    public async Task<RoomDto> UpdateRoomAsync(int id, UpdateRoomRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms
            .Include(r => r.RoomType)
            .Include(r => r.Amenities)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room", id);

        var roomNumber = request.RoomNumber.Trim().ToUpperInvariant();
        if (await _dbContext.Rooms.AnyAsync(r => r.RoomNumber == roomNumber && r.Id != id, cancellationToken))
            throw new ConflictException($"Room number '{roomNumber}' already exists.");

        var roomType = await _dbContext.RoomTypes.FindAsync([request.RoomTypeId], cancellationToken)
            ?? throw new NotFoundException("RoomType", request.RoomTypeId);

        room.RoomNumber = roomNumber;
        room.Floor = request.Floor;
        room.RoomTypeId = request.RoomTypeId;
        room.RoomType = roomType;
        room.Capacity = request.Capacity;
        room.BasePrice = request.BasePrice;
        room.Status = request.Status;
        room.Description = request.Description?.Trim();
        room.ImageUrl = request.ImageUrl?.Trim();
        room.UpdatedAt = DateTime.UtcNow;

        if (request.Amenities is not null)
        {
            _dbContext.RoomAmenities.RemoveRange(room.Amenities);
            room.Amenities.Clear();
            foreach (var amenity in request.Amenities.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct())
            {
                room.Amenities.Add(new RoomAmenity { RoomId = room.Id, Name = amenity.Trim() });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("RoomUpdated", "Room", room.Id.ToString(), newValues: $"{room.RoomNumber} ({room.Status})", cancellationToken: cancellationToken);

        return MapToDto(room);
    }

    public async Task UpdateRoomStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room", id);

        var oldStatus = room.Status;
        room.Status = status;
        room.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("RoomStatusChanged", "Room", room.Id.ToString(), oldValues: oldStatus.ToString(), newValues: status.ToString(), cancellationToken: cancellationToken);
    }

    public async Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Room", id);

        var hasReservations = await _dbContext.ReservationRooms.AnyAsync(rr => rr.RoomId == id, cancellationToken);
        if (hasReservations)
            throw new BusinessRuleException("Cannot delete a room that has reservation history. Set it to OutOfService instead.");

        _dbContext.Rooms.Remove(room);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("RoomDeleted", "Room", id.ToString(), oldValues: room.RoomNumber, cancellationToken: cancellationToken);
    }

    private static RoomDto MapToDto(Room r) => new(
        r.Id,
        r.RoomNumber,
        r.Floor,
        r.RoomTypeId,
        r.RoomType?.Name ?? string.Empty,
        r.Capacity,
        r.BasePrice,
        r.Status,
        r.Description,
        r.ImageUrl,
        r.Amenities.Select(a => a.Name).ToList());
}
