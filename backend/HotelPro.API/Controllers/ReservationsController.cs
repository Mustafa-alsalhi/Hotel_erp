using FluentValidation;
using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Reservations;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;
    private readonly IValidator<CreateReservationRequest> _validator;

    public ReservationsController(IReservationService reservationService, IValidator<CreateReservationRequest> validator)
    {
        _reservationService = reservationService;
        _validator = validator;
    }

    [HttpGet]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<PagedResult<ReservationDto>>> GetReservations(
        [FromQuery] PaginationQuery query,
        [FromQuery] ReservationStatus? status,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
        => Ok(await _reservationService.GetReservationsAsync(query, status, fromDate, toDate, cancellationToken));

    [HttpGet("{id:int}")]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<ReservationDto>> GetReservation(int id, CancellationToken cancellationToken)
        => Ok(await _reservationService.GetReservationByIdAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(PermissionsCatalog.Reservations.Create)]
    public async Task<ActionResult<ReservationDto>> CreateReservation([FromBody] CreateReservationRequest request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _reservationService.CreateReservationAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetReservation), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(PermissionsCatalog.Reservations.Update)]
    public async Task<ActionResult<ReservationDto>> UpdateReservation(int id, [FromBody] UpdateReservationRequest request, CancellationToken cancellationToken)
        => Ok(await _reservationService.UpdateReservationAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/confirm")]
    [HasPermission(PermissionsCatalog.Reservations.Update)]
    public async Task<ActionResult<ReservationDto>> ConfirmReservation(int id, CancellationToken cancellationToken)
        => Ok(await _reservationService.ConfirmReservationAsync(id, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    [HasPermission(PermissionsCatalog.Reservations.Cancel)]
    public async Task<ActionResult<ReservationDto>> CancelReservation(int id, [FromBody] CancelReservationRequest request, CancellationToken cancellationToken)
        => Ok(await _reservationService.CancelReservationAsync(id, request.Reason, cancellationToken));

    [HttpGet("calendar")]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<IReadOnlyList<CalendarBookingDto>>> GetCalendar(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        CancellationToken cancellationToken)
        => Ok(await _reservationService.GetCalendarBookingsAsync(startDate, endDate, cancellationToken));
}
