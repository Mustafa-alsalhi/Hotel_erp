using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.Operations;

public record CheckInRequest(int ReservationId, string? IdVerifiedMethod, decimal SecurityDeposit, string? Notes);

public record CheckOutRequest(int ReservationId, string? Notes);

public record CheckInOutResultDto(
    int ReservationId,
    string ReservationNumber,
    ReservationStatus ReservationStatus,
    DateTime Timestamp,
    IReadOnlyList<string> RoomNumbers,
    decimal? RemainingBalance);

public record GuestServiceDto(int Id, string Name, string Category, string? Description, decimal Price, bool IsActive);

public record UpsertGuestServiceRequest(string Name, string Category, string? Description, decimal Price, bool IsActive);

public record GuestServiceRequestDto(
    int Id,
    int GuestServiceId,
    string ServiceName,
    int ReservationId,
    string ReservationNumber,
    int? RoomId,
    string? RoomNumber,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    GuestServiceRequestStatus Status,
    int? AssignedStaffUserId,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    bool AddedToInvoice,
    string? Notes);

public record CreateGuestServiceRequest(int GuestServiceId, int ReservationId, int? RoomId, int Quantity, bool AddToInvoice, string? Notes);

public record UpdateServiceRequestStatus(GuestServiceRequestStatus Status, int? AssignedStaffUserId, string? Notes);

public record HousekeepingTaskDto(
    int Id,
    int RoomId,
    string RoomNumber,
    int Floor,
    int? AssignedToUserId,
    string? AssignedToName,
    TaskPriority Priority,
    HousekeepingTaskStatus Status,
    DateTime ScheduledFor,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    string? Notes);

public record CreateHousekeepingTaskRequest(int RoomId, int? AssignedToUserId, TaskPriority Priority, DateTime ScheduledFor, string? Notes);

public record UpdateHousekeepingTaskRequest(HousekeepingTaskStatus Status, int? AssignedToUserId, string? Notes);

public record MaintenanceRequestDto(
    int Id,
    int RoomId,
    string RoomNumber,
    string IssueType,
    string Description,
    TaskPriority Priority,
    MaintenanceStatus Status,
    int? AssignedTechnicianUserId,
    string? AssignedTechnicianName,
    bool RequiresOutOfService,
    DateTime ReportedAt,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    string? ResolutionNotes);

public record CreateMaintenanceRequest(int RoomId, string IssueType, string Description, TaskPriority Priority, bool RequiresOutOfService);

public record UpdateMaintenanceRequest(MaintenanceStatus Status, int? AssignedTechnicianUserId, string? ResolutionNotes);

public interface IFrontDeskService
{
    Task<CheckInOutResultDto> CheckInAsync(CheckInRequest request, CancellationToken cancellationToken = default);
    Task<CheckInOutResultDto> CheckOutAsync(CheckOutRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<object>> GetTodayArrivalsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<object>> GetTodayDeparturesAsync(CancellationToken cancellationToken = default);
}

public interface IGuestServicesService
{
    Task<IReadOnlyList<GuestServiceDto>> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<GuestServiceDto> CreateServiceAsync(UpsertGuestServiceRequest request, CancellationToken cancellationToken = default);
    Task<GuestServiceDto> UpdateServiceAsync(int id, UpsertGuestServiceRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<GuestServiceRequestDto>> GetRequestsAsync(PaginationQuery query, GuestServiceRequestStatus? status = null, CancellationToken cancellationToken = default);
    Task<GuestServiceRequestDto> CreateRequestAsync(CreateGuestServiceRequest request, CancellationToken cancellationToken = default);
    Task<GuestServiceRequestDto> UpdateRequestStatusAsync(int id, UpdateServiceRequestStatus request, CancellationToken cancellationToken = default);
}

public interface IHousekeepingService
{
    Task<PagedResult<HousekeepingTaskDto>> GetTasksAsync(PaginationQuery query, HousekeepingTaskStatus? status = null, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskDto> CreateTaskAsync(CreateHousekeepingTaskRequest request, CancellationToken cancellationToken = default);
    Task<HousekeepingTaskDto> UpdateTaskAsync(int id, UpdateHousekeepingTaskRequest request, CancellationToken cancellationToken = default);
}

public interface IMaintenanceService
{
    Task<PagedResult<MaintenanceRequestDto>> GetRequestsAsync(PaginationQuery query, MaintenanceStatus? status = null, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestDto> CreateRequestAsync(CreateMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<MaintenanceRequestDto> UpdateRequestAsync(int id, UpdateMaintenanceRequest request, CancellationToken cancellationToken = default);
}
