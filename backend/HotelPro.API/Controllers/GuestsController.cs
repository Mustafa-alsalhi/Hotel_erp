using FluentValidation;
using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GuestsController : ControllerBase
{
    private readonly IGuestService _guestService;
    private readonly IValidator<UpsertGuestRequest> _validator;

    public GuestsController(IGuestService guestService, IValidator<UpsertGuestRequest> validator)
    {
        _guestService = guestService;
        _validator = validator;
    }

    [HttpGet]
    [HasPermission(PermissionsCatalog.Guests.View)]
    public async Task<ActionResult<PagedResult<GuestDto>>> GetGuests([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        var includeSensitive = User.IsInRole(RoleNames.SuperAdmin) || User.IsInRole(RoleNames.HotelManager) || User.IsInRole(RoleNames.Receptionist);
        return Ok(await _guestService.GetGuestsAsync(query, includeSensitive, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [HasPermission(PermissionsCatalog.Guests.View)]
    public async Task<ActionResult<GuestDto>> GetGuest(int id, CancellationToken cancellationToken)
    {
        var includeSensitive = User.IsInRole(RoleNames.SuperAdmin) || User.IsInRole(RoleNames.HotelManager) || User.IsInRole(RoleNames.Receptionist);
        return Ok(await _guestService.GetGuestByIdAsync(id, includeSensitive, cancellationToken));
    }

    [HttpPost]
    [HasPermission(PermissionsCatalog.Guests.Create)]
    public async Task<ActionResult<GuestDto>> CreateGuest([FromBody] UpsertGuestRequest request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _guestService.CreateGuestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetGuest), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(PermissionsCatalog.Guests.Update)]
    public async Task<ActionResult<GuestDto>> UpdateGuest(int id, [FromBody] UpsertGuestRequest request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _guestService.UpdateGuestAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [HasPermission(PermissionsCatalog.Guests.Delete)]
    public async Task<IActionResult> DeleteGuest(int id, CancellationToken cancellationToken)
    {
        await _guestService.DeleteGuestAsync(id, cancellationToken);
        return NoContent();
    }
}
