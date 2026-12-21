using HotelPro.API.Authorization;
using HotelPro.Application.Features.Operations;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/front-desk")]
public class FrontDeskController : ControllerBase
{
    private readonly IFrontDeskService _frontDeskService;

    public FrontDeskController(IFrontDeskService frontDeskService) => _frontDeskService = frontDeskService;

    [HttpGet("arrivals")]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<IReadOnlyList<object>>> GetArrivals(CancellationToken cancellationToken)
        => Ok(await _frontDeskService.GetTodayArrivalsAsync(cancellationToken));

    [HttpGet("departures")]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<IReadOnlyList<object>>> GetDepartures(CancellationToken cancellationToken)
        => Ok(await _frontDeskService.GetTodayDeparturesAsync(cancellationToken));

    [HttpPost("check-in")]
    [HasPermission(PermissionsCatalog.Reservations.CheckIn)]
    public async Task<ActionResult<CheckInOutResultDto>> CheckIn([FromBody] CheckInRequest request, CancellationToken cancellationToken)
        => Ok(await _frontDeskService.CheckInAsync(request, cancellationToken));

    [HttpPost("check-out")]
    [HasPermission(PermissionsCatalog.Reservations.CheckOut)]
    public async Task<ActionResult<CheckInOutResultDto>> CheckOut([FromBody] CheckOutRequest request, CancellationToken cancellationToken)
        => Ok(await _frontDeskService.CheckOutAsync(request, cancellationToken));
}
