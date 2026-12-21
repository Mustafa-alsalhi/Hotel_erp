using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Features.Auth;
using HotelPro.Domain.Entities.Identity;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Identity;
using HotelPro.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HotelPro.Infrastructure.Services.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUser,
        IAuditService auditService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
        _auditService = auditService;
        _configuration = configuration;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            await _auditService.LogAsync("LoginFailed", "User", request.Email, details: "Invalid email", userEmailOverride: request.Email, cancellationToken: cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            await _auditService.LogAsync("LoginBlocked", "User", user.Id.ToString(), details: "Account is deactivated", userIdOverride: user.Id, userEmailOverride: user.Email, cancellationToken: cancellationToken);
            throw new ForbiddenException("This account has been deactivated.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _auditService.LogAsync("AccountLockedOut", "User", user.Id.ToString(), details: "Account is currently locked out", userIdOverride: user.Id, userEmailOverride: user.Email, cancellationToken: cancellationToken);
            throw new ForbiddenException("Account is locked due to multiple failed login attempts. Please try again later.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            if (await _userManager.IsLockedOutAsync(user))
            {
                await _auditService.LogAsync("AccountLockedOut", "User", user.Id.ToString(), details: "Too many failed login attempts", userIdOverride: user.Id, userEmailOverride: user.Email, cancellationToken: cancellationToken);
                throw new ForbiddenException("Account is locked due to multiple failed login attempts. Please try again later.");
            }
            await _auditService.LogAsync("LoginFailed", "User", user.Id.ToString(), details: "Invalid password", userIdOverride: user.Id, userEmailOverride: user.Email, cancellationToken: cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(user, cancellationToken);
        var (accessToken, jwtId, expiresAt) = _jwtTokenService.GenerateAccessToken(user.Id, user.Email!, user.FullName, roles, permissions);

        var rawRefreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshExpiryDays = int.TryParse(_configuration["Jwt:RefreshTokenExpirationDays"], out var days) ? days : 7;

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _jwtTokenService.HashToken(rawRefreshToken),
            JwtId = jwtId,
            TokenFamilyId = Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(refreshExpiryDays),
            CreatedByIp = _currentUser.IpAddress
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("LoginSucceeded", "User", user.Id.ToString(), details: "User logged in", userIdOverride: user.Id, userEmailOverride: user.Email, cancellationToken: cancellationToken);

        return new AuthResponse(
            accessToken,
            rawRefreshToken,
            expiresAt,
            new UserProfileDto(user.Id, user.Email!, user.FullName, roles, permissions));
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        // Refresh Token Reuse Detection: if token was already used or revoked, revoke the entire token family!
        if (existingToken.IsUsed || existingToken.IsRevoked)
        {
            var familyTokens = await _dbContext.RefreshTokens
                .Where(t => t.TokenFamilyId == existingToken.TokenFamilyId && !t.IsRevoked)
                .ToListAsync(cancellationToken);

            foreach (var token in familyTokens)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedReason = "Refresh token reuse detected - family revoked";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("RefreshTokenReuseDetected", "RefreshToken", existingToken.Id.ToString(), details: $"Revoked token family {existingToken.TokenFamilyId}", userIdOverride: existingToken.UserId, cancellationToken: cancellationToken);

            throw new UnauthorizedException("Security alert: refresh token reuse detected. Please log in again.");
        }

        if (existingToken.ExpiresAt <= DateTime.UtcNow)
        {
            existingToken.IsRevoked = true;
            existingToken.RevokedAt = DateTime.UtcNow;
            existingToken.RevokedReason = "Expired";
            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token has expired.");
        }

        var user = await _userManager.FindByIdAsync(existingToken.UserId.ToString());
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("User account is unavailable.");
        }

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(user, cancellationToken);
        var (accessToken, jwtId, expiresAt) = _jwtTokenService.GenerateAccessToken(user.Id, user.Email!, user.FullName, roles, permissions);

        var newRawRefreshToken = _jwtTokenService.GenerateRefreshToken();
        var newTokenHash = _jwtTokenService.HashToken(newRawRefreshToken);
        var refreshExpiryDays = int.TryParse(_configuration["Jwt:RefreshTokenExpirationDays"], out var days) ? days : 7;

        existingToken.IsUsed = true;
        existingToken.ReplacedByTokenHash = newTokenHash;

        var newRefreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newTokenHash,
            JwtId = jwtId,
            TokenFamilyId = existingToken.TokenFamilyId,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshExpiryDays),
            CreatedByIp = _currentUser.IpAddress
        };

        _dbContext.RefreshTokens.Add(newRefreshToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            newRawRefreshToken,
            expiresAt,
            new UserProfileDto(user.Id, user.Email!, user.FullName, roles, permissions));
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var tokenHash = _jwtTokenService.HashToken(refreshToken);
            var existing = await _dbContext.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

            if (existing is not null && !existing.IsRevoked)
            {
                existing.IsRevoked = true;
                existing.RevokedAt = DateTime.UtcNow;
                existing.RevokedReason = "User logged out";
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        else if (_currentUser.UserId.HasValue)
        {
            var activeTokens = await _dbContext.RefreshTokens
                .Where(t => t.UserId == _currentUser.UserId.Value && !t.IsRevoked && !t.IsUsed)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedReason = "User logged out";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (_currentUser.UserId.HasValue)
        {
            await _auditService.LogAsync("Logout", "User", _currentUser.UserId.Value.ToString(), cancellationToken: cancellationToken);
        }
    }

    public async Task<UserProfileDto> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User", userId);

        var (roles, permissions) = await GetUserRolesAndPermissionsAsync(user, cancellationToken);
        return new UserProfileDto(user.Id, user.Email!, user.FullName, roles, permissions);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User", userId);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new BusinessRuleException(errors);
        }

        // Revoke all active refresh tokens on password change
        var activeTokens = await _dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && !t.IsRevoked)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
            token.RevokedReason = "Password changed";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PasswordChanged", "User", user.Id.ToString(), cancellationToken: cancellationToken);
    }

    private async Task<(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions)> GetUserRolesAndPermissionsAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        if (roles.Count == 0)
        {
            return (roles, Array.Empty<string>());
        }

        var roleIds = await _dbContext.Roles
            .Where(r => r.Name != null && roles.Contains(r.Name))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var permissions = await _dbContext.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);

        return (roles, permissions);
    }
}
