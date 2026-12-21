using HotelPro.Application.Common.Models;
using HotelPro.Domain.Enums;

namespace HotelPro.Application.Features.DashboardReports;

public record DashboardChartPointDto(string Label, decimal Revenue, decimal Expenses, decimal OccupancyRate);

public record RecentReservationSummaryDto(int Id, string ReservationNumber, string GuestName, DateOnly CheckInDate, DateOnly CheckOutDate, ReservationStatus Status, decimal TotalAmount);

public record DashboardSummaryDto(
    int TotalRooms,
    int AvailableRooms,
    int OccupiedRooms,
    int CleaningRooms,
    int MaintenanceRooms,
    int OutOfServiceRooms,
    decimal OccupancyRate,
    int ActiveReservations,
    int ExpectedArrivalsToday,
    int ExpectedDeparturesToday,
    decimal? TotalRevenue,
    decimal? TotalPayments,
    decimal? TotalExpenses,
    decimal? NetRevenue,
    int UnreadNotificationsCount,
    int LowStockItemsCount,
    IReadOnlyList<DashboardChartPointDto> RevenueChart,
    IReadOnlyList<RecentReservationSummaryDto> RecentReservations);

public class ReportFilterQuery : PaginationQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public record ReportRowDto(IReadOnlyDictionary<string, object?> Columns);

public record ReportResultDto(
    string ReportName,
    IReadOnlyList<string> Headers,
    PagedResult<Dictionary<string, object?>> Data,
    IReadOnlyDictionary<string, object?> Summary);

public record NotificationDto(int Id, NotificationType Type, string Title, string Message, string? LinkUrl, bool IsRead, DateTime CreatedAt);

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(bool includeFinance, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<ReportResultDto> GenerateReportAsync(string reportType, ReportFilterQuery query, CancellationToken cancellationToken = default);
    Task<byte[]> ExportReportCsvAsync(string reportType, ReportFilterQuery query, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetNotificationsAsync(PaginationQuery query, bool unreadOnly = false, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(CancellationToken cancellationToken = default);
}
