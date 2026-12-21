using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Operations;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HousekeepingController : ControllerBase
{
    private readonly IHousekeepingService _service;

    public HousekeepingController(IHousekeepingService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionsCatalog.Housekeeping.View)]
    public async Task<ActionResult<PagedResult<HousekeepingTaskDto>>> GetTasks(
        [FromQuery] PaginationQuery query,
        [FromQuery] HousekeepingTaskStatus? status,
        CancellationToken cancellationToken)
        => Ok(await _service.GetTasksAsync(query, status, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionsCatalog.Housekeeping.Create)]
    public async Task<ActionResult<HousekeepingTaskDto>> CreateTask([FromBody] CreateHousekeepingTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateTaskAsync(request, cancellationToken));

    [HttpPatch("{id:int}")]
    [HasPermission(PermissionsCatalog.Housekeeping.Update)]
    public async Task<ActionResult<HousekeepingTaskDto>> UpdateTask(int id, [FromBody] UpdateHousekeepingTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateTaskAsync(id, request, cancellationToken));
}
