using HotelPro.Application.Common.Interfaces;
using HotelPro.Domain.Entities.Identity;
using HotelPro.Infrastructure.Persistence;

namespace HotelPro.Infrastructure.Services.Auth;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public AuditService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        string? oldValues = null,
        string? newValues = null,
        string? details = null,
        int? userIdOverride = null,
        string? userEmailOverride = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            UserId = userIdOverride ?? _currentUser.UserId,
            UserEmail = userEmailOverride ?? _currentUser.Email,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValues = oldValues,
            NewValues = newValues,
            Details = details,
            IpAddress = _currentUser.IpAddress,
            Timestamp = DateTime.UtcNow
        };

        _dbContext.AuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
