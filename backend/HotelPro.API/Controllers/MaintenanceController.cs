using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Operations;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _service;

    public MaintenanceController(IMaintenanceService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionsCatalog.Maintenance.View)]
    public async Task<ActionResult<PagedResult<MaintenanceRequestDto>>> GetRequests(
        [FromQuery] PaginationQuery query,
        [FromQuery] MaintenanceStatus? status,
        CancellationToken cancellationToken)
        => Ok(await _service.GetRequestsAsync(query, status, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionsCatalog.Maintenance.Create)]
    public async Task<ActionResult<MaintenanceRequestDto>> CreateRequest([FromBody] CreateMaintenanceRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateRequestAsync(request, cancellationToken));

    [HttpPatch("{id:int}")]
    [HasPermission(PermissionsCatalog.Maintenance.Update)]
    public async Task<ActionResult<MaintenanceRequestDto>> UpdateRequest(int id, [FromBody] UpdateMaintenanceRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateRequestAsync(id, request, cancellationToken));
}
