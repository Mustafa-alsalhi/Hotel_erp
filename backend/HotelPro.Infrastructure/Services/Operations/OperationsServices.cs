using System.Data;
using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Operations;
using HotelPro.Domain.Entities.Finance;
using HotelPro.Domain.Entities.Notifications;
using HotelPro.Domain.Entities.Operations;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Operations;

public class FrontDeskService : IFrontDeskService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public FrontDeskService(ApplicationDbContext dbContext, ICurrentUserService currentUser, IAuditService auditService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task<CheckInOutResultDto> CheckInAsync(CheckInRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var reservation = await _dbContext.Reservations
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.Room)
            .FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken)
            ?? throw new NotFoundException("Reservation", request.ReservationId);

        if (reservation.Status is not (ReservationStatus.Confirmed or ReservationStatus.Pending))
            throw new BusinessRuleException($"Cannot check in a reservation with status '{reservation.Status}'.");

        foreach (var rr in reservation.ReservationRooms)
        {
            if (rr.Room.Status is RoomStatus.OutOfService or RoomStatus.Maintenance or RoomStatus.Occupied or RoomStatus.Cleaning)
                throw new BusinessRuleException($"Room {rr.Room.RoomNumber} is not ready for check-in (current status: {rr.Room.Status}).");
        }

        var oldStatus = reservation.Status;
        reservation.Status = ReservationStatus.CheckedIn;
        reservation.UpdatedAt = DateTime.UtcNow;

        var now = DateTime.UtcNow;
        var userId = _currentUser.UserId ?? 0;

        foreach (var rr in reservation.ReservationRooms)
        {
            rr.Room.Status = RoomStatus.Occupied;
            rr.Room.UpdatedAt = now;

            _dbContext.CheckIns.Add(new CheckIn
            {
                ReservationId = reservation.Id,
                GuestId = reservation.PrimaryGuestId,
                RoomId = rr.RoomId,
                CheckedInAt = now,
                CheckedInByUserId = userId,
                IdVerifiedMethod = request.IdVerifiedMethod,
                SecurityDeposit = request.SecurityDeposit,
                Notes = request.Notes
            });
        }

        reservation.StatusHistories.Add(new ReservationStatusHistory
        {
            FromStatus = oldStatus,
            ToStatus = ReservationStatus.CheckedIn,
            ChangedByUserId = _currentUser.UserId,
            ChangedByEmail = _currentUser.Email,
            Reason = "Guest checked in"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("CheckIn", "Reservation", reservation.Id.ToString(), oldValues: oldStatus.ToString(), newValues: ReservationStatus.CheckedIn.ToString(), cancellationToken: cancellationToken);

        return new CheckInOutResultDto(
            reservation.Id,
            reservation.ReservationNumber,
            reservation.Status,
            now,
            reservation.ReservationRooms.Select(rr => rr.Room.RoomNumber).ToList(),
            null);
    }

    public async Task<CheckInOutResultDto> CheckOutAsync(CheckOutRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var reservation = await _dbContext.Reservations
            .Include(r => r.ReservationRooms).ThenInclude(rr => rr.Room)
            .FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken)
            ?? throw new NotFoundException("Reservation", request.ReservationId);

        if (reservation.Status != ReservationStatus.CheckedIn)
            throw new BusinessRuleException($"Cannot check out a reservation with status '{reservation.Status}'.");

        var invoice = await _dbContext.Invoices.FirstOrDefaultAsync(i => i.ReservationId == reservation.Id, cancellationToken);
        var remainingBalance = invoice is not null ? invoice.TotalAmount - invoice.PaidAmount : 0m;

        var settings = await _dbContext.HotelSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var autoCreateHk = settings?.AutoCreateHousekeepingOnCheckOut ?? true;

        var now = DateTime.UtcNow;
        var userId = _currentUser.UserId ?? 0;

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.UpdatedAt = now;

        foreach (var rr in reservation.ReservationRooms)
        {
            rr.Room.Status = RoomStatus.Cleaning;
            rr.Room.UpdatedAt = now;

            _dbContext.CheckOuts.Add(new CheckOut
            {
                ReservationId = reservation.Id,
                RoomId = rr.RoomId,
                CheckedOutAt = now,
                CheckedOutByUserId = userId,
                FinalSettledAmount = invoice?.PaidAmount ?? 0m,
                Notes = request.Notes
            });

            if (autoCreateHk)
            {
                _dbContext.HousekeepingTasks.Add(new HousekeepingTask
                {
                    RoomId = rr.RoomId,
                    Priority = TaskPriority.High,
                    Status = HousekeepingTaskStatus.Pending,
                    ScheduledFor = now,
                    Notes = $"Post check-out cleaning for {reservation.ReservationNumber}"
                });
            }
        }

        reservation.StatusHistories.Add(new ReservationStatusHistory
        {
            FromStatus = ReservationStatus.CheckedIn,
            ToStatus = ReservationStatus.CheckedOut,
            ChangedByUserId = _currentUser.UserId,
            ChangedByEmail = _currentUser.Email,
            Reason = "Guest checked out"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _auditService.LogAsync("CheckOut", "Reservation", reservation.Id.ToString(), oldValues: ReservationStatus.CheckedIn.ToString(), newValues: ReservationStatus.CheckedOut.ToString(), cancellationToken: cancellationToken);

        return new CheckInOutResultDto(
            reservation.Id,
            reservation.ReservationNumber,
            reservation.Status,
            now,
            reservation.ReservationRooms.Select(rr => rr.Room.RoomNumber).ToList(),
            remainingBalance);
    }

    public async Task<IReadOnlyList<object>> GetTodayArrivalsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _dbContext.Reservations
            .AsNoTracking()
            .Where(r => r.CheckInDate == today && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending))
            .Select(r => new
            {
                r.Id,
                r.ReservationNumber,
                GuestName = r.PrimaryGuest.FirstName + " " + r.PrimaryGuest.LastName,
                r.PrimaryGuest.Phone,
                r.CheckInDate,
                r.CheckOutDate,
                r.Status,
                Rooms = r.ReservationRooms.Select(rr => rr.Room.RoomNumber).ToList()
            })
            .Cast<object>()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<object>> GetTodayDeparturesAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _dbContext.Reservations
            .AsNoTracking()
            .Where(r => r.CheckOutDate <= today && r.Status == ReservationStatus.CheckedIn)
            .Select(r => new
            {
                r.Id,
                r.ReservationNumber,
                GuestName = r.PrimaryGuest.FirstName + " " + r.PrimaryGuest.LastName,
                r.PrimaryGuest.Phone,
                r.CheckInDate,
                r.CheckOutDate,
                r.Status,
                Rooms = r.ReservationRooms.Select(rr => rr.Room.RoomNumber).ToList()
            })
            .Cast<object>()
            .ToListAsync(cancellationToken);
    }
}

public class GuestServicesService : IGuestServicesService
{
    private readonly ApplicationDbContext _dbContext;

    public GuestServicesService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<GuestServiceDto>> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.GuestServices
            .AsNoTracking()
            .OrderBy(s => s.Category).ThenBy(s => s.Name)
            .Select(s => new GuestServiceDto(s.Id, s.Name, s.Category, s.Description, s.Price, s.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<GuestServiceDto> CreateServiceAsync(UpsertGuestServiceRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new GuestService
        {
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            Price = request.Price,
            IsActive = request.IsActive
        };
        _dbContext.GuestServices.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new GuestServiceDto(entity.Id, entity.Name, entity.Category, entity.Description, entity.Price, entity.IsActive);
    }

    public async Task<GuestServiceDto> UpdateServiceAsync(int id, UpsertGuestServiceRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.GuestServices.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("GuestService", id);

        entity.Name = request.Name.Trim();
        entity.Category = request.Category.Trim();
        entity.Description = request.Description?.Trim();
        entity.Price = request.Price;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new GuestServiceDto(entity.Id, entity.Name, entity.Category, entity.Description, entity.Price, entity.IsActive);
    }

    public async Task<PagedResult<GuestServiceRequestDto>> GetRequestsAsync(PaginationQuery query, GuestServiceRequestStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.GuestServiceRequests
            .AsNoTracking()
            .Include(r => r.GuestService)
            .Include(r => r.Reservation)
            .Include(r => r.Room)
            .AsQueryable();

        if (status.HasValue) q = q.Where(r => r.Status == status.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(r => r.RequestedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(r => new GuestServiceRequestDto(
                r.Id, r.GuestServiceId, r.GuestService.Name, r.ReservationId, r.Reservation.ReservationNumber,
                r.RoomId, r.Room != null ? r.Room.RoomNumber : null, r.Quantity, r.UnitPrice, r.TotalPrice,
                r.Status, r.AssignedStaffUserId, r.RequestedAt, r.CompletedAt, r.AddedToInvoice, r.Notes))
            .ToListAsync(cancellationToken);

        return new PagedResult<GuestServiceRequestDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<GuestServiceRequestDto> CreateRequestAsync(CreateGuestServiceRequest request, CancellationToken cancellationToken = default)
    {
        var service = await _dbContext.GuestServices.FirstOrDefaultAsync(s => s.Id == request.GuestServiceId && s.IsActive, cancellationToken)
            ?? throw new NotFoundException("GuestService", request.GuestServiceId);

        var reservation = await _dbContext.Reservations.FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken)
            ?? throw new NotFoundException("Reservation", request.ReservationId);

        var totalPrice = service.Price * request.Quantity;
        var entity = new GuestServiceRequest
        {
            GuestServiceId = service.Id,
            ReservationId = reservation.Id,
            RoomId = request.RoomId,
            Quantity = request.Quantity,
            UnitPrice = service.Price,
            TotalPrice = totalPrice,
            Status = GuestServiceRequestStatus.Pending,
            AddedToInvoice = request.AddToInvoice,
            Notes = request.Notes?.Trim()
        };

        _dbContext.GuestServiceRequests.Add(entity);

        if (request.AddToInvoice)
        {
            var invoice = await _dbContext.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.ReservationId == reservation.Id, cancellationToken);
            if (invoice is not null && invoice.Status != InvoiceStatus.Cancelled)
            {
                invoice.Items.Add(new InvoiceItem
                {
                    Description = $"Service: {service.Name} x{request.Quantity}",
                    ItemType = "GuestService",
                    Quantity = request.Quantity,
                    UnitPrice = service.Price,
                    TaxAmount = 0m,
                    LineTotal = totalPrice
                });
                invoice.SubTotal += totalPrice;
                invoice.TotalAmount += totalPrice;
                if (invoice.Status == InvoiceStatus.Paid && invoice.TotalAmount > invoice.PaidAmount)
                {
                    invoice.Status = InvoiceStatus.PartiallyPaid;
                }
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var roomNumber = request.RoomId.HasValue
            ? await _dbContext.Rooms.Where(r => r.Id == request.RoomId).Select(r => r.RoomNumber).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new GuestServiceRequestDto(
            entity.Id, entity.GuestServiceId, service.Name, entity.ReservationId, reservation.ReservationNumber,
            entity.RoomId, roomNumber, entity.Quantity, entity.UnitPrice, entity.TotalPrice,
            entity.Status, entity.AssignedStaffUserId, entity.RequestedAt, entity.CompletedAt, entity.AddedToInvoice, entity.Notes);
    }

    public async Task<GuestServiceRequestDto> UpdateRequestStatusAsync(int id, UpdateServiceRequestStatus request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.GuestServiceRequests
            .Include(r => r.GuestService)
            .Include(r => r.Reservation)
            .Include(r => r.Room)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("GuestServiceRequest", id);

        entity.Status = request.Status;
        if (request.AssignedStaffUserId.HasValue) entity.AssignedStaffUserId = request.AssignedStaffUserId;
        if (!string.IsNullOrWhiteSpace(request.Notes)) entity.Notes = request.Notes.Trim();
        if (request.Status == GuestServiceRequestStatus.Completed) entity.CompletedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new GuestServiceRequestDto(
            entity.Id, entity.GuestServiceId, entity.GuestService.Name, entity.ReservationId, entity.Reservation.ReservationNumber,
            entity.RoomId, entity.Room?.RoomNumber, entity.Quantity, entity.UnitPrice, entity.TotalPrice,
            entity.Status, entity.AssignedStaffUserId, entity.RequestedAt, entity.CompletedAt, entity.AddedToInvoice, entity.Notes);
    }
}

public class HousekeepingService : IHousekeepingService
{
    private readonly ApplicationDbContext _dbContext;

    public HousekeepingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<HousekeepingTaskDto>> GetTasksAsync(PaginationQuery query, HousekeepingTaskStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.HousekeepingTasks.AsNoTracking().Include(t => t.Room).AsQueryable();
        if (status.HasValue) q = q.Where(t => t.Status == status.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(t => t.Priority)
            .ThenByDescending(t => t.ScheduledFor)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(t => new HousekeepingTaskDto(
                t.Id, t.RoomId, t.Room.RoomNumber, t.Room.Floor, t.AssignedToUserId, t.AssignedToName,
                t.Priority, t.Status, t.ScheduledFor, t.StartedAt, t.CompletedAt, t.Notes))
            .ToListAsync(cancellationToken);

        return new PagedResult<HousekeepingTaskDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<HousekeepingTaskDto> CreateTaskAsync(CreateHousekeepingTaskRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken)
            ?? throw new NotFoundException("Room", request.RoomId);

        string? staffName = null;
        if (request.AssignedToUserId.HasValue)
        {
            staffName = await _dbContext.Users.Where(u => u.Id == request.AssignedToUserId.Value).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        }

        var task = new HousekeepingTask
        {
            RoomId = room.Id,
            AssignedToUserId = request.AssignedToUserId,
            AssignedToName = staffName,
            Priority = request.Priority,
            Status = request.AssignedToUserId.HasValue ? HousekeepingTaskStatus.Assigned : HousekeepingTaskStatus.Pending,
            ScheduledFor = request.ScheduledFor,
            Notes = request.Notes?.Trim()
        };

        if (room.Status == RoomStatus.Available)
        {
            room.Status = RoomStatus.Cleaning;
        }

        _dbContext.HousekeepingTasks.Add(task);
        _dbContext.Notifications.Add(new Notification
        {
            TargetUserId = request.AssignedToUserId,
            TargetRole = "HousekeepingStaff",
            Type = NotificationType.HousekeepingTask,
            Title = "New Housekeeping Task",
            Message = $"Room {room.RoomNumber} requires cleaning ({request.Priority} priority).",
            LinkUrl = "/housekeeping"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new HousekeepingTaskDto(task.Id, task.RoomId, room.RoomNumber, room.Floor, task.AssignedToUserId, task.AssignedToName, task.Priority, task.Status, task.ScheduledFor, task.StartedAt, task.CompletedAt, task.Notes);
    }

    public async Task<HousekeepingTaskDto> UpdateTaskAsync(int id, UpdateHousekeepingTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.HousekeepingTasks.Include(t => t.Room).FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException("HousekeepingTask", id);

        task.Status = request.Status;
        if (request.AssignedToUserId.HasValue)
        {
            task.AssignedToUserId = request.AssignedToUserId;
            task.AssignedToName = await _dbContext.Users.Where(u => u.Id == request.AssignedToUserId.Value).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.Notes)) task.Notes = request.Notes.Trim();

        if (request.Status == HousekeepingTaskStatus.InProgress && !task.StartedAt.HasValue)
        {
            task.StartedAt = DateTime.UtcNow;
            if (task.Room.Status != RoomStatus.OutOfService && task.Room.Status != RoomStatus.Maintenance)
                task.Room.Status = RoomStatus.Cleaning;
        }
        else if (request.Status == HousekeepingTaskStatus.Completed)
        {
            task.CompletedAt = DateTime.UtcNow;
            if (task.Room.Status == RoomStatus.Cleaning)
            {
                task.Room.Status = RoomStatus.Available;
            }
        }

        task.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new HousekeepingTaskDto(task.Id, task.RoomId, task.Room.RoomNumber, task.Room.Floor, task.AssignedToUserId, task.AssignedToName, task.Priority, task.Status, task.ScheduledFor, task.StartedAt, task.CompletedAt, task.Notes);
    }
}

public class MaintenanceService : IMaintenanceService
{
    private readonly ApplicationDbContext _dbContext;

    public MaintenanceService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<MaintenanceRequestDto>> GetRequestsAsync(PaginationQuery query, MaintenanceStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.MaintenanceRequests.AsNoTracking().Include(m => m.Room).AsQueryable();
        if (status.HasValue) q = q.Where(m => m.Status == status.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(m => m.Priority)
            .ThenByDescending(m => m.ReportedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(m => new MaintenanceRequestDto(
                m.Id, m.RoomId, m.Room.RoomNumber, m.IssueType, m.Description, m.Priority, m.Status,
                m.AssignedTechnicianUserId, m.AssignedTechnicianName, m.RequiresOutOfService,
                m.ReportedAt, m.ResolvedAt, m.ClosedAt, m.ResolutionNotes))
            .ToListAsync(cancellationToken);

        return new PagedResult<MaintenanceRequestDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<MaintenanceRequestDto> CreateRequestAsync(CreateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.Rooms.FirstOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken)
            ?? throw new NotFoundException("Room", request.RoomId);

        var entity = new MaintenanceRequest
        {
            RoomId = room.Id,
            IssueType = request.IssueType.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = MaintenanceStatus.Open,
            RequiresOutOfService = request.RequiresOutOfService
        };

        if (request.RequiresOutOfService)
        {
            room.Status = RoomStatus.OutOfService;
        }
        else if (room.Status == RoomStatus.Available)
        {
            room.Status = RoomStatus.Maintenance;
        }

        _dbContext.MaintenanceRequests.Add(entity);
        _dbContext.Notifications.Add(new Notification
        {
            TargetRole = "MaintenanceManager",
            Type = NotificationType.MaintenanceRequest,
            Title = "New Maintenance Request",
            Message = $"Room {room.RoomNumber}: {entity.IssueType} ({entity.Priority} priority).",
            LinkUrl = "/maintenance"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new MaintenanceRequestDto(entity.Id, entity.RoomId, room.RoomNumber, entity.IssueType, entity.Description, entity.Priority, entity.Status, entity.AssignedTechnicianUserId, entity.AssignedTechnicianName, entity.RequiresOutOfService, entity.ReportedAt, entity.ResolvedAt, entity.ClosedAt, entity.ResolutionNotes);
    }

    public async Task<MaintenanceRequestDto> UpdateRequestAsync(int id, UpdateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.MaintenanceRequests.Include(m => m.Room).FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            ?? throw new NotFoundException("MaintenanceRequest", id);

        entity.Status = request.Status;
        if (request.AssignedTechnicianUserId.HasValue)
        {
            entity.AssignedTechnicianUserId = request.AssignedTechnicianUserId;
            entity.AssignedTechnicianName = await _dbContext.Users.Where(u => u.Id == request.AssignedTechnicianUserId.Value).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.ResolutionNotes))
            entity.ResolutionNotes = request.ResolutionNotes.Trim();

        if (request.Status == MaintenanceStatus.Resolved && !entity.ResolvedAt.HasValue)
            entity.ResolvedAt = DateTime.UtcNow;

        if (request.Status == MaintenanceStatus.Closed)
        {
            entity.ClosedAt = DateTime.UtcNow;
            if (!entity.ResolvedAt.HasValue) entity.ResolvedAt = DateTime.UtcNow;

            if (entity.Room.Status is RoomStatus.OutOfService or RoomStatus.Maintenance)
            {
                entity.Room.Status = RoomStatus.Cleaning;
            }
        }

        entity.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new MaintenanceRequestDto(entity.Id, entity.RoomId, entity.Room.RoomNumber, entity.IssueType, entity.Description, entity.Priority, entity.Status, entity.AssignedTechnicianUserId, entity.AssignedTechnicianName, entity.RequiresOutOfService, entity.ReportedAt, entity.ResolvedAt, entity.ClosedAt, entity.ResolutionNotes);
    }
}
