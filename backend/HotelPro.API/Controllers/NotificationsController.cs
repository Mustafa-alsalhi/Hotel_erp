using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.DashboardReports;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationsController(INotificationService service) => _service = service;

    [HttpGet]
    [HasPermission(PermissionsCatalog.Notifications.View)]
    public async Task<ActionResult<PagedResult<NotificationDto>>> GetNotifications([FromQuery] PaginationQuery query, [FromQuery] bool unreadOnly = false, CancellationToken cancellationToken = default)
        => Ok(await _service.GetNotificationsAsync(query, unreadOnly, cancellationToken));

    [HttpGet("unread-count")]
    [HasPermission(PermissionsCatalog.Notifications.View)]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await _service.GetUnreadCountAsync(cancellationToken));

    [HttpPost("{id:int}/read")]
    [HasPermission(PermissionsCatalog.Notifications.View)]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        await _service.MarkAsReadAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    [HasPermission(PermissionsCatalog.Notifications.View)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await _service.MarkAllAsReadAsync(cancellationToken);
        return NoContent();
    }
}
