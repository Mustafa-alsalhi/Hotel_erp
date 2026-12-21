using FluentValidation;
using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly IValidator<CreateRoomRequest> _createValidator;

    public RoomsController(IRoomService roomService, IValidator<CreateRoomRequest> createValidator)
    {
        _roomService = roomService;
        _createValidator = createValidator;
    }

    [HttpGet("types")]
    [HasPermission(PermissionsCatalog.RoomTypes.View)]
    public async Task<ActionResult<IReadOnlyList<RoomTypeDto>>> GetRoomTypes(CancellationToken cancellationToken)
        => Ok(await _roomService.GetRoomTypesAsync(cancellationToken));

    [HttpPost("types")]
    [HasPermission(PermissionsCatalog.RoomTypes.Create)]
    public async Task<ActionResult<RoomTypeDto>> CreateRoomType([FromBody] UpsertRoomTypeRequest request, CancellationToken cancellationToken)
        => Ok(await _roomService.CreateRoomTypeAsync(request, cancellationToken));

    [HttpPut("types/{id:int}")]
    [HasPermission(PermissionsCatalog.RoomTypes.Update)]
    public async Task<ActionResult<RoomTypeDto>> UpdateRoomType(int id, [FromBody] UpsertRoomTypeRequest request, CancellationToken cancellationToken)
        => Ok(await _roomService.UpdateRoomTypeAsync(id, request, cancellationToken));

    [HttpDelete("types/{id:int}")]
    [HasPermission(PermissionsCatalog.RoomTypes.Delete)]
    public async Task<IActionResult> DeleteRoomType(int id, CancellationToken cancellationToken)
    {
        await _roomService.DeleteRoomTypeAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    [HasPermission(PermissionsCatalog.Rooms.View)]
    public async Task<ActionResult<PagedResult<RoomDto>>> GetRooms(
        [FromQuery] PaginationQuery query,
        [FromQuery] int? floor,
        [FromQuery] RoomStatus? status,
        [FromQuery] int? roomTypeId,
        CancellationToken cancellationToken)
        => Ok(await _roomService.GetRoomsAsync(query, floor, status, roomTypeId, cancellationToken));

    [HttpGet("{id:int}")]
    [HasPermission(PermissionsCatalog.Rooms.View)]
    public async Task<ActionResult<RoomDto>> GetRoom(int id, CancellationToken cancellationToken)
        => Ok(await _roomService.GetRoomByIdAsync(id, cancellationToken));

    [HttpGet("available")]
    [HasPermission(PermissionsCatalog.Rooms.View)]
    public async Task<ActionResult<IReadOnlyList<RoomDto>>> GetAvailableRooms(
        [FromQuery] DateOnly checkIn,
        [FromQuery] DateOnly checkOut,
        [FromQuery] int? roomTypeId,
        CancellationToken cancellationToken)
        => Ok(await _roomService.GetAvailableRoomsAsync(checkIn, checkOut, roomTypeId, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionsCatalog.Rooms.Create)]
    public async Task<ActionResult<RoomDto>> CreateRoom([FromBody] CreateRoomRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _roomService.CreateRoomAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetRoom), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(PermissionsCatalog.Rooms.Update)]
    public async Task<ActionResult<RoomDto>> UpdateRoom(int id, [FromBody] UpdateRoomRequest request, CancellationToken cancellationToken)
        => Ok(await _roomService.UpdateRoomAsync(id, request, cancellationToken));

    [HttpPatch("{id:int}/status")]
    [HasPermission(PermissionsCatalog.Rooms.ManageStatus)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] RoomStatus status, CancellationToken cancellationToken)
    {
        await _roomService.UpdateRoomStatusAsync(id, status, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [HasPermission(PermissionsCatalog.Rooms.Delete)]
    public async Task<IActionResult> DeleteRoom(int id, CancellationToken cancellationToken)
    {
        await _roomService.DeleteRoomAsync(id, cancellationToken);
        return NoContent();
    }
}
