using HotelPro.API.Authorization;
using HotelPro.Application.Features.DashboardReports;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) => _dashboardService = dashboardService;

    [HttpGet("summary")]
    [HasPermission(PermissionsCatalog.Dashboard.View)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var includeFinance = User.IsInRole(RoleNames.SuperAdmin)
                             || User.IsInRole(RoleNames.HotelManager)
                             || User.IsInRole(RoleNames.Accountant);
        return Ok(await _dashboardService.GetSummaryAsync(includeFinance, cancellationToken));
    }
}
