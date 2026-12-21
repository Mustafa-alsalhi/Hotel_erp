using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Hotel;

public class HotelSettingsService : IHotelSettingsService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public HotelSettingsService(ApplicationDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<HotelSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _dbContext.HotelSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new HotelSettings();
            _dbContext.HotelSettings.Add(settings);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapToDto(settings);
    }

    public async Task<HotelSettingsDto> UpdateSettingsAsync(UpdateHotelSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await _dbContext.HotelSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new HotelSettings();
            _dbContext.HotelSettings.Add(settings);
        }

        settings.HotelName = request.HotelName.Trim();
        settings.LogoUrl = request.LogoUrl?.Trim();
        settings.Address = request.Address.Trim();
        settings.City = request.City.Trim();
        settings.Country = request.Country.Trim();
        settings.Phone = request.Phone.Trim();
        settings.Email = request.Email.Trim();
        settings.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        settings.CurrencySymbol = request.CurrencySymbol.Trim();
        settings.TimeZone = request.TimeZone.Trim();
        settings.TaxRatePercentage = request.TaxRatePercentage;
        settings.InvoicePrefix = request.InvoicePrefix.Trim().ToUpperInvariant();
        settings.ReservationPrefix = request.ReservationPrefix.Trim().ToUpperInvariant();
        settings.DefaultCheckInTime = request.DefaultCheckInTime;
        settings.DefaultCheckOutTime = request.DefaultCheckOutTime;
        settings.CancellationWindowHours = request.CancellationWindowHours;
        settings.AutoCreateHousekeepingOnCheckOut = request.AutoCreateHousekeepingOnCheckOut;
        settings.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("SettingsUpdated", "HotelSettings", settings.Id.ToString(), cancellationToken: cancellationToken);

        return MapToDto(settings);
    }

    private static HotelSettingsDto MapToDto(HotelSettings s) => new(
        s.Id, s.HotelName, s.LogoUrl, s.Address, s.City, s.Country, s.Phone, s.Email,
        s.CurrencyCode, s.CurrencySymbol, s.TimeZone, s.TaxRatePercentage,
        s.InvoicePrefix, s.ReservationPrefix, s.DefaultCheckInTime, s.DefaultCheckOutTime,
        s.CancellationWindowHours, s.AutoCreateHousekeepingOnCheckOut);
}
