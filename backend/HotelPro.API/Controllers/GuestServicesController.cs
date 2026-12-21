using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Operations;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/guest-services")]
public class GuestServicesController : ControllerBase
{
    private readonly IGuestServicesService _service;

    public GuestServicesController(IGuestServicesService service) => _service = service;

    [HttpGet("catalog")]
    [HasPermission(PermissionsCatalog.GuestServices.View)]
    public async Task<ActionResult<IReadOnlyList<GuestServiceDto>>> GetCatalog(CancellationToken cancellationToken)
        => Ok(await _service.GetCatalogAsync(cancellationToken));

    [HttpPost("catalog")]
    [HasPermission(PermissionsCatalog.GuestServices.Update)]
    public async Task<ActionResult<GuestServiceDto>> CreateService([FromBody] UpsertGuestServiceRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateServiceAsync(request, cancellationToken));

    [HttpPut("catalog/{id:int}")]
    [HasPermission(PermissionsCatalog.GuestServices.Update)]
    public async Task<ActionResult<GuestServiceDto>> UpdateService(int id, [FromBody] UpsertGuestServiceRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateServiceAsync(id, request, cancellationToken));

    [HttpGet("requests")]
    [HasPermission(PermissionsCatalog.GuestServices.View)]
    public async Task<ActionResult<PagedResult<GuestServiceRequestDto>>> GetRequests(
        [FromQuery] PaginationQuery query,
        [FromQuery] GuestServiceRequestStatus? status,
        CancellationToken cancellationToken)
        => Ok(await _service.GetRequestsAsync(query, status, cancellationToken));

    [HttpPost("requests")]
    [HasPermission(PermissionsCatalog.GuestServices.Create)]
    public async Task<ActionResult<GuestServiceRequestDto>> CreateRequest([FromBody] CreateGuestServiceRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateRequestAsync(request, cancellationToken));

    [HttpPatch("requests/{id:int}")]
    [HasPermission(PermissionsCatalog.GuestServices.Update)]
    public async Task<ActionResult<GuestServiceRequestDto>> UpdateRequest(int id, [FromBody] UpdateServiceRequestStatus request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateRequestStatusAsync(id, request, cancellationToken));
}
