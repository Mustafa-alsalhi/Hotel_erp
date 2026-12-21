using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Auth;
using HotelPro.Domain.Entities.Identity;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Identity;
using HotelPro.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Auth;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ApplicationDbContext dbContext,
        IAuditService auditService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(u => (u.Email != null && u.Email.Contains(term)) || u.FullName.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var users = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();
        var userRolesLookup = await (
            from ur in _dbContext.UserRoles.AsNoTracking()
            join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, RoleName = r.Name! }
        ).ToListAsync(cancellationToken);

        var items = users.Select(u => new UserDto(
            u.Id,
            u.Email ?? string.Empty,
            u.FullName,
            u.PhoneNumber,
            u.IsActive,
            u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
            userRolesLookup.Where(x => x.UserId == u.Id).Select(x => x.RoleName).ToList(),
            u.CreatedAt,
            u.LastLoginAt)).ToList();

        return new PagedResult<UserDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (existing is not null)
        {
            throw new ConflictException($"A user with email '{request.Email}' already exists.");
        }

        foreach (var roleName in request.Roles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                throw new NotFoundException("Role", roleName);
            }
        }

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", createResult.Errors.Select(e => e.Description)));
        }

        var roleResult = await _userManager.AddToRolesAsync(user, request.Roles);
        if (!roleResult.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }

        await _auditService.LogAsync("UserCreated", "User", user.Id.ToString(), newValues: $"{user.Email} ({string.Join(",", request.Roles)})", cancellationToken: cancellationToken);

        return new UserDto(user.Id, user.Email!, user.FullName, user.PhoneNumber, user.IsActive, false, request.Roles.ToList(), user.CreatedAt, user.LastLoginAt);
    }

    public async Task<UserDto> UpdateUserAsync(int userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User", userId);

        foreach (var roleName in request.Roles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                throw new NotFoundException("Role", roleName);
            }
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.IsActive = request.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new BusinessRuleException(string.Join("; ", updateResult.Errors.Select(e => e.Description)));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var toRemove = currentRoles.Except(request.Roles).ToList();
        var toAdd = request.Roles.Except(currentRoles).ToList();

        if (toRemove.Count > 0) await _userManager.RemoveFromRolesAsync(user, toRemove);
        if (toAdd.Count > 0) await _userManager.AddToRolesAsync(user, toAdd);

        await _auditService.LogAsync("UserUpdated", "User", user.Id.ToString(), newValues: $"Active={user.IsActive}, Roles={string.Join(",", request.Roles)}", cancellationToken: cancellationToken);

        return new UserDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.PhoneNumber,
            user.IsActive,
            user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow,
            request.Roles.ToList(),
            user.CreatedAt,
            user.LastLoginAt);
    }

    public async Task ToggleLockAsync(int userId, bool lockAccount, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User", userId);

        await _userManager.SetLockoutEndDateAsync(user, lockAccount ? DateTimeOffset.UtcNow.AddYears(100) : null);
        await _auditService.LogAsync(lockAccount ? "UserLocked" : "UserUnlocked", "User", user.Id.ToString(), cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .Select(r => new RoleDto(
                r.Id,
                r.Name ?? string.Empty,
                r.Description,
                _dbContext.RolePermissions.Count(rp => rp.RoleId == r.Id)))
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PermissionDto>> GetAllPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(p.Id, p.Code, p.Module, p.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetRolePermissionsAsync(int roleId, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Roles.AnyAsync(r => r.Id == roleId, cancellationToken);
        if (!exists) throw new NotFoundException("Role", roleId);

        return await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.Permission.Code)
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateRolePermissionsAsync(int roleId, UpdateRolePermissionsRequest request, CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException("Role", roleId);

        var requestedCodes = request.PermissionCodes.Distinct().ToList();
        var permissions = await _dbContext.Permissions
            .Where(p => requestedCodes.Contains(p.Code))
            .ToListAsync(cancellationToken);

        var existing = await _dbContext.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(cancellationToken);

        _dbContext.RolePermissions.RemoveRange(existing);

        foreach (var permission in permissions)
        {
            _dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permission.Id
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("RolePermissionsUpdated", "Role", role.Id.ToString(), details: $"Updated {permissions.Count} permissions for {role.Name}", cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(a => a.Action.Contains(term) || a.EntityName.Contains(term) || (a.UserEmail != null && a.UserEmail.Contains(term)));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(a => a.Timestamp)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(a => new AuditLogDto(a.Id, a.UserId, a.UserEmail, a.Action, a.EntityName, a.EntityId, a.Details, a.IpAddress, a.Timestamp))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }
}
