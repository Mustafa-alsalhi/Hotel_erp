using System.Text;
using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.DashboardReports;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.DashboardReports;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(bool includeFinance, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var rooms = await _dbContext.Rooms.AsNoTracking().Select(r => r.Status).ToListAsync(cancellationToken);

        var totalRooms = rooms.Count;
        var available = rooms.Count(s => s == RoomStatus.Available);
        var occupied = rooms.Count(s => s == RoomStatus.Occupied);
        var cleaning = rooms.Count(s => s == RoomStatus.Cleaning);
        var maintenance = rooms.Count(s => s == RoomStatus.Maintenance);
        var outOfService = rooms.Count(s => s == RoomStatus.OutOfService);

        // Exclude OutOfService rooms from occupancy denominator as required
        var operationalRooms = totalRooms - outOfService;
        var occupancyRate = operationalRooms > 0 ? Math.Round((decimal)occupied / operationalRooms * 100m, 2) : 0m;

        var activeReservations = await _dbContext.Reservations.AsNoTracking()
            .CountAsync(r => r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.CheckedIn, cancellationToken);

        var expectedArrivalsToday = await _dbContext.Reservations.AsNoTracking()
            .CountAsync(r => r.CheckInDate == today && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending), cancellationToken);

        var expectedDeparturesToday = await _dbContext.Reservations.AsNoTracking()
            .CountAsync(r => r.CheckOutDate == today && r.Status == ReservationStatus.CheckedIn, cancellationToken);

        decimal? totalRevenue = null, totalPayments = null, totalExpenses = null, netRevenue = null;
        var chart = new List<DashboardChartPointDto>();

        if (includeFinance)
        {
            totalRevenue = await _dbContext.RevenueRecords.AsNoTracking().SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
            totalPayments = await _dbContext.Payments.AsNoTracking().Where(p => !p.IsReversed).SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
            totalExpenses = await _dbContext.Expenses.AsNoTracking().SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
            netRevenue = totalRevenue - totalExpenses;

            for (var i = 5; i >= 0; i--)
            {
                var monthStart = new DateOnly(today.Year, today.Month, 1).AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                var mRev = await _dbContext.RevenueRecords.AsNoTracking()
                    .Where(r => r.RecordDate >= monthStart && r.RecordDate <= monthEnd)
                    .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
                var mExp = await _dbContext.Expenses.AsNoTracking()
                    .Where(e => e.ExpenseDate >= monthStart && e.ExpenseDate <= monthEnd)
                    .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
                chart.Add(new DashboardChartPointDto(monthStart.ToString("MMM yyyy"), mRev, mExp, occupancyRate));
            }
        }

        var unreadNotifications = await _dbContext.Notifications.AsNoTracking().CountAsync(n => !n.IsRead, cancellationToken);
        var lowStockCount = await _dbContext.InventoryItems.AsNoTracking().CountAsync(i => i.QuantityOnHand <= i.MinimumStockLevel, cancellationToken);

        var recentReservations = await _dbContext.Reservations
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .Select(r => new RecentReservationSummaryDto(
                r.Id, r.ReservationNumber, r.PrimaryGuest.FirstName + " " + r.PrimaryGuest.LastName,
                r.CheckInDate, r.CheckOutDate, r.Status, r.TotalAmount))
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            totalRooms, available, occupied, cleaning, maintenance, outOfService, occupancyRate,
            activeReservations, expectedArrivalsToday, expectedDeparturesToday,
            totalRevenue, totalPayments, totalExpenses, netRevenue,
            unreadNotifications, lowStockCount, chart, recentReservations);
    }
}

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _dbContext;

    public ReportService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReportResultDto> GenerateReportAsync(string reportType, ReportFilterQuery query, CancellationToken cancellationToken = default)
    {
        var key = reportType.Trim().ToLowerInvariant();
        var (headers, rows, summary) = key switch
        {
            "occupancy" => await BuildOccupancyReportAsync(query, cancellationToken),
            "reservations" => await BuildReservationsReportAsync(query, cancellationToken),
            "revenue" => await BuildRevenueReportAsync(query, cancellationToken),
            "expenses" => await BuildExpensesReportAsync(query, cancellationToken),
            "payments" => await BuildPaymentsReportAsync(query, cancellationToken),
            "room-status" => await BuildRoomStatusReportAsync(cancellationToken),
            "guests" => await BuildGuestsReportAsync(query, cancellationToken),
            "housekeeping" => await BuildHousekeepingReportAsync(cancellationToken),
            "maintenance" => await BuildMaintenanceReportAsync(cancellationToken),
            "inventory" => await BuildInventoryReportAsync(cancellationToken),
            "employees" => await BuildEmployeesReportAsync(cancellationToken),
            _ => throw new NotFoundException("Report", reportType)
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(r => r.Values.Any(v => v?.ToString()?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)).ToList();
        }

        var totalCount = rows.Count;
        var pagedRows = rows
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToList();

        return new ReportResultDto(
            reportType,
            headers,
            new PagedResult<Dictionary<string, object?>>
            {
                Items = pagedRows,
                TotalCount = totalCount,
                PageNumber = query.NormalizedPageNumber,
                PageSize = query.NormalizedPageSize
            },
            summary);
    }

    public async Task<byte[]> ExportReportCsvAsync(string reportType, ReportFilterQuery query, CancellationToken cancellationToken = default)
    {
        query.PageNumber = 1;
        query.PageSize = 200;
        var report = await GenerateReportAsync(reportType, query, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", report.Headers.Select(EscapeCsv)));
        foreach (var row in report.Data.Items)
        {
            var values = report.Headers.Select(h => EscapeCsv(row.GetValueOrDefault(h)?.ToString() ?? string.Empty));
            sb.AppendLine(string.Join(",", values));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return [.. preamble, .. body];
    }

    private static string EscapeCsv(string val)
    {
        if (val.Contains(',') || val.Contains('"') || val.Contains('\n'))
            return $"\"{val.Replace("\"", "\"\"")}\"";
        return val;
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildOccupancyReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var rooms = await _dbContext.Rooms.AsNoTracking().Include(r => r.RoomType).ToListAsync(ct);
        var operational = rooms.Count(r => r.Status != RoomStatus.OutOfService);
        var occupied = rooms.Count(r => r.Status == RoomStatus.Occupied);
        var rate = operational > 0 ? Math.Round((decimal)occupied / operational * 100m, 2) : 0m;

        var rows = rooms.GroupBy(r => r.RoomType.Name).Select(g => new Dictionary<string, object?>
        {
            ["RoomType"] = g.Key,
            ["TotalRooms"] = g.Count(),
            ["Occupied"] = g.Count(r => r.Status == RoomStatus.Occupied),
            ["Available"] = g.Count(r => r.Status == RoomStatus.Available),
            ["OutOfService"] = g.Count(r => r.Status == RoomStatus.OutOfService)
        }).ToList();

        return (["RoomType", "TotalRooms", "Occupied", "Available", "OutOfService"], rows, new Dictionary<string, object?> { ["OccupancyRate"] = rate, ["OperationalRooms"] = operational });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildReservationsReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var q = _dbContext.Reservations.AsNoTracking().Include(r => r.PrimaryGuest).AsQueryable();
        if (query.FromDate.HasValue) q = q.Where(r => r.CheckInDate >= query.FromDate.Value);
        if (query.ToDate.HasValue) q = q.Where(r => r.CheckOutDate <= query.ToDate.Value);
        var list = await q.OrderByDescending(r => r.CheckInDate).ToListAsync(ct);

        var rows = list.Select(r => new Dictionary<string, object?>
        {
            ["ReservationNumber"] = r.ReservationNumber,
            ["Guest"] = r.PrimaryGuest.FullName,
            ["CheckInDate"] = r.CheckInDate.ToString("yyyy-MM-dd"),
            ["CheckOutDate"] = r.CheckOutDate.ToString("yyyy-MM-dd"),
            ["Status"] = r.Status.ToString(),
            ["TotalAmount"] = r.TotalAmount
        }).ToList();

        return (["ReservationNumber", "Guest", "CheckInDate", "CheckOutDate", "Status", "TotalAmount"], rows, new Dictionary<string, object?> { ["TotalCount"] = list.Count, ["TotalValue"] = list.Sum(x => x.TotalAmount) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildRevenueReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var q = _dbContext.RevenueRecords.AsNoTracking().AsQueryable();
        if (query.FromDate.HasValue) q = q.Where(r => r.RecordDate >= query.FromDate.Value);
        if (query.ToDate.HasValue) q = q.Where(r => r.RecordDate <= query.ToDate.Value);
        var list = await q.OrderByDescending(r => r.RecordDate).ToListAsync(ct);

        var rows = list.Select(r => new Dictionary<string, object?>
        {
            ["Date"] = r.RecordDate.ToString("yyyy-MM-dd"),
            ["Source"] = r.Source,
            ["Amount"] = r.Amount,
            ["Notes"] = r.Notes
        }).ToList();

        return (["Date", "Source", "Amount", "Notes"], rows, new Dictionary<string, object?> { ["TotalRevenue"] = list.Sum(x => x.Amount) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildExpensesReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var q = _dbContext.Expenses.AsNoTracking().Include(e => e.ExpenseCategory).AsQueryable();
        if (query.FromDate.HasValue) q = q.Where(e => e.ExpenseDate >= query.FromDate.Value);
        if (query.ToDate.HasValue) q = q.Where(e => e.ExpenseDate <= query.ToDate.Value);
        var list = await q.OrderByDescending(e => e.ExpenseDate).ToListAsync(ct);

        var rows = list.Select(e => new Dictionary<string, object?>
        {
            ["Date"] = e.ExpenseDate.ToString("yyyy-MM-dd"),
            ["Category"] = e.ExpenseCategory.Name,
            ["Title"] = e.Title,
            ["Amount"] = e.Amount,
            ["Approved"] = e.IsApproved ? "Yes" : "No"
        }).ToList();

        return (["Date", "Category", "Title", "Amount", "Approved"], rows, new Dictionary<string, object?> { ["TotalExpenses"] = list.Sum(x => x.Amount) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildPaymentsReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var list = await _dbContext.Payments.AsNoTracking().Include(p => p.Invoice).OrderByDescending(p => p.PaidAt).ToListAsync(ct);
        var rows = list.Select(p => new Dictionary<string, object?>
        {
            ["PaymentNumber"] = p.PaymentNumber,
            ["InvoiceNumber"] = p.Invoice.InvoiceNumber,
            ["Method"] = p.PaymentMethod.ToString(),
            ["Amount"] = p.Amount,
            ["PaidAt"] = p.PaidAt.ToString("yyyy-MM-dd HH:mm"),
            ["Reversed"] = p.IsReversed ? "Yes" : "No"
        }).ToList();

        return (["PaymentNumber", "InvoiceNumber", "Method", "Amount", "PaidAt", "Reversed"], rows, new Dictionary<string, object?> { ["NetCollected"] = list.Where(p => !p.IsReversed).Sum(p => p.Amount) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildRoomStatusReportAsync(CancellationToken ct)
    {
        var list = await _dbContext.Rooms.AsNoTracking().Include(r => r.RoomType).OrderBy(r => r.RoomNumber).ToListAsync(ct);
        var rows = list.Select(r => new Dictionary<string, object?>
        {
            ["RoomNumber"] = r.RoomNumber,
            ["Floor"] = r.Floor,
            ["RoomType"] = r.RoomType.Name,
            ["BasePrice"] = r.BasePrice,
            ["Status"] = r.Status.ToString()
        }).ToList();

        return (["RoomNumber", "Floor", "RoomType", "BasePrice", "Status"], rows, new Dictionary<string, object?> { ["TotalRooms"] = list.Count });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildGuestsReportAsync(ReportFilterQuery query, CancellationToken ct)
    {
        var list = await _dbContext.Guests.AsNoTracking().OrderBy(g => g.FirstName).ToListAsync(ct);
        var rows = list.Select(g => new Dictionary<string, object?>
        {
            ["FullName"] = g.FullName,
            ["Email"] = g.Email,
            ["Phone"] = g.Phone,
            ["Nationality"] = g.Nationality,
            ["VIP"] = g.IsVip ? "Yes" : "No"
        }).ToList();

        return (["FullName", "Email", "Phone", "Nationality", "VIP"], rows, new Dictionary<string, object?> { ["TotalGuests"] = list.Count });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildHousekeepingReportAsync(CancellationToken ct)
    {
        var list = await _dbContext.HousekeepingTasks.AsNoTracking().Include(t => t.Room).OrderByDescending(t => t.ScheduledFor).ToListAsync(ct);
        var rows = list.Select(t => new Dictionary<string, object?>
        {
            ["RoomNumber"] = t.Room.RoomNumber,
            ["AssignedTo"] = t.AssignedToName ?? "Unassigned",
            ["Priority"] = t.Priority.ToString(),
            ["Status"] = t.Status.ToString(),
            ["ScheduledFor"] = t.ScheduledFor.ToString("yyyy-MM-dd HH:mm")
        }).ToList();

        return (["RoomNumber", "AssignedTo", "Priority", "Status", "ScheduledFor"], rows, new Dictionary<string, object?> { ["TotalTasks"] = list.Count, ["Completed"] = list.Count(t => t.Status == HousekeepingTaskStatus.Completed) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildMaintenanceReportAsync(CancellationToken ct)
    {
        var list = await _dbContext.MaintenanceRequests.AsNoTracking().Include(m => m.Room).OrderByDescending(m => m.ReportedAt).ToListAsync(ct);
        var rows = list.Select(m => new Dictionary<string, object?>
        {
            ["RoomNumber"] = m.Room.RoomNumber,
            ["IssueType"] = m.IssueType,
            ["Priority"] = m.Priority.ToString(),
            ["Status"] = m.Status.ToString(),
            ["Technician"] = m.AssignedTechnicianName ?? "Unassigned",
            ["ReportedAt"] = m.ReportedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();

        return (["RoomNumber", "IssueType", "Priority", "Status", "Technician", "ReportedAt"], rows, new Dictionary<string, object?> { ["TotalRequests"] = list.Count, ["Open"] = list.Count(m => m.Status == MaintenanceStatus.Open) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildInventoryReportAsync(CancellationToken ct)
    {
        var list = await _dbContext.InventoryItems.AsNoTracking().Include(i => i.InventoryCategory).OrderBy(i => i.Name).ToListAsync(ct);
        var rows = list.Select(i => new Dictionary<string, object?>
        {
            ["Sku"] = i.Sku,
            ["Name"] = i.Name,
            ["Category"] = i.InventoryCategory.Name,
            ["QuantityOnHand"] = i.QuantityOnHand,
            ["MinimumStock"] = i.MinimumStockLevel,
            ["Unit"] = i.Unit,
            ["LowStock"] = i.QuantityOnHand <= i.MinimumStockLevel ? "Yes" : "No"
        }).ToList();

        return (["Sku", "Name", "Category", "QuantityOnHand", "MinimumStock", "Unit", "LowStock"], rows, new Dictionary<string, object?> { ["TotalItems"] = list.Count, ["LowStockCount"] = list.Count(i => i.QuantityOnHand <= i.MinimumStockLevel) });
    }

    private async Task<(IReadOnlyList<string>, List<Dictionary<string, object?>>, IReadOnlyDictionary<string, object?>)> BuildEmployeesReportAsync(CancellationToken ct)
    {
        var list = await _dbContext.Employees.AsNoTracking().Include(e => e.Department).OrderBy(e => e.EmployeeCode).ToListAsync(ct);
        var rows = list.Select(e => new Dictionary<string, object?>
        {
            ["EmployeeCode"] = e.EmployeeCode,
            ["FullName"] = e.FullName,
            ["Department"] = e.Department.Name,
            ["JobTitle"] = e.JobTitle,
            ["Status"] = e.Status.ToString(),
            ["HireDate"] = e.HireDate.ToString("yyyy-MM-dd")
        }).ToList();

        return (["EmployeeCode", "FullName", "Department", "JobTitle", "Status", "HireDate"], rows, new Dictionary<string, object?> { ["TotalEmployees"] = list.Count });
    }
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public NotificationService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<NotificationDto>> GetNotificationsAsync(PaginationQuery query, bool unreadOnly = false, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId;
        var roles = _currentUser.Roles;

        var q = _dbContext.Notifications.AsNoTracking()
            .Where(n => (n.TargetUserId == null && n.TargetRole == null)
                        || (userId.HasValue && n.TargetUserId == userId.Value)
                        || (n.TargetRole != null && roles.Contains(n.TargetRole)));

        if (unreadOnly) q = q.Where(n => !n.IsRead);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(n => n.CreatedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Message, n.LinkUrl, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId;
        var roles = _currentUser.Roles;

        return await _dbContext.Notifications.AsNoTracking()
            .CountAsync(n => !n.IsRead && ((n.TargetUserId == null && n.TargetRole == null)
                                          || (userId.HasValue && n.TargetUserId == userId.Value)
                                          || (n.TargetRole != null && roles.Contains(n.TargetRole))), cancellationToken);
    }

    public async Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications.FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException("Notification", id);

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        var unread = await _dbContext.Notifications.Where(n => !n.IsRead).ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
