using HotelPro.API.Authorization;
using HotelPro.Application.Features.DashboardReports;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService) => _reportService = reportService;

    [HttpGet("{reportType}")]
    [HasPermission(PermissionsCatalog.Reports.ViewReports)]
    public async Task<ActionResult<ReportResultDto>> GenerateReport(string reportType, [FromQuery] ReportFilterQuery query, CancellationToken cancellationToken)
        => Ok(await _reportService.GenerateReportAsync(reportType, query, cancellationToken));

    [HttpGet("{reportType}/export")]
    [HasPermission(PermissionsCatalog.Reports.ExportReports)]
    public async Task<IActionResult> ExportCsv(string reportType, [FromQuery] ReportFilterQuery query, CancellationToken cancellationToken)
    {
        var bytes = await _reportService.ExportReportCsvAsync(reportType, query, cancellationToken);
        return File(bytes, "text/csv; charset=utf-8", $"hotelpro-{reportType}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
