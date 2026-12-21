namespace HotelPro.Application.Common.Interfaces;

public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    IReadOnlyList<string> Roles { get; }
    string? IpAddress { get; }
    bool IsAuthenticated { get; }
}

public interface IJwtTokenService
{
    (string AccessToken, string JwtId, DateTime ExpiresAt) GenerateAccessToken(
        int userId,
        string email,
        string fullName,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions);

    string GenerateRefreshToken();
    string HashToken(string token);
}

public interface IAuditService
{
    Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        string? oldValues = null,
        string? newValues = null,
        string? details = null,
        int? userIdOverride = null,
        string? userEmailOverride = null,
        CancellationToken cancellationToken = default);
}
