using FluentValidation;
using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Auth;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _userService;
    private readonly IValidator<CreateUserRequest> _createValidator;

    public UsersController(IUserManagementService userService, IValidator<CreateUserRequest> createValidator)
    {
        _userService = userService;
        _createValidator = createValidator;
    }

    [HttpGet]
    [HasPermission(PermissionsCatalog.Users.View)]
    public async Task<ActionResult<PagedResult<UserDto>>> GetUsers([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetUsersAsync(query, cancellationToken));
    }

    [HttpPost]
    [HasPermission(PermissionsCatalog.Users.ManageUsers)]
    public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _userService.CreateUserAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetUsers), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [HasPermission(PermissionsCatalog.Users.ManageUsers)]
    public async Task<ActionResult<UserDto>> UpdateUser(int id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _userService.UpdateUserAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/lock")]
    [HasPermission(PermissionsCatalog.Users.ManageUsers)]
    public async Task<IActionResult> ToggleLock(int id, [FromQuery] bool lockAccount = true, CancellationToken cancellationToken = default)
    {
        await _userService.ToggleLockAsync(id, lockAccount, cancellationToken);
        return NoContent();
    }

    [HttpGet("roles")]
    [HasPermission(PermissionsCatalog.Users.View)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetRolesAsync(cancellationToken));
    }

    [HttpGet("permissions")]
    [HasPermission(PermissionsCatalog.Users.View)]
    public async Task<ActionResult<IReadOnlyList<PermissionDto>>> GetAllPermissions(CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetAllPermissionsAsync(cancellationToken));
    }

    [HttpGet("roles/{roleId:int}/permissions")]
    [HasPermission(PermissionsCatalog.Users.ManagePermissions)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRolePermissions(int roleId, CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetRolePermissionsAsync(roleId, cancellationToken));
    }

    [HttpPut("roles/{roleId:int}/permissions")]
    [HasPermission(PermissionsCatalog.Users.ManagePermissions)]
    public async Task<IActionResult> UpdateRolePermissions(int roleId, [FromBody] UpdateRolePermissionsRequest request, CancellationToken cancellationToken)
    {
        await _userService.UpdateRolePermissionsAsync(roleId, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("audit-logs")]
    [HasPermission(PermissionsCatalog.Users.ViewAuditLogs)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _userService.GetAuditLogsAsync(query, cancellationToken));
    }
}
