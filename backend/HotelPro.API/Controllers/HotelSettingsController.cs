using HotelPro.API.Authorization;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/hotel-settings")]
public class HotelSettingsController : ControllerBase
{
    private readonly IHotelSettingsService _service;

    public HotelSettingsController(IHotelSettingsService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionsCatalog.Settings.View)]
    public async Task<ActionResult<HotelSettingsDto>> Get(CancellationToken cancellationToken)
        => Ok(await _service.GetSettingsAsync(cancellationToken));

    [HttpPut]
    [HasPermission(PermissionsCatalog.Settings.ManageSettings)]
    public async Task<ActionResult<HotelSettingsDto>> Update([FromBody] UpdateHotelSettingsRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateSettingsAsync(request, cancellationToken));
}
