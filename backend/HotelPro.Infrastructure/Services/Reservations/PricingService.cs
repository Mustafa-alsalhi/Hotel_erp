using HotelPro.Application.Features.Reservations;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Reservations;

public class PricingService : IPricingService
{
    private readonly ApplicationDbContext _dbContext;

    public PricingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<RatePlanDto>> GetRatePlansAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.RatePlans
            .AsNoTracking()
            .OrderBy(rp => rp.Name)
            .Select(rp => new RatePlanDto(
                rp.Id, rp.Name, rp.Code, rp.Description, rp.DiscountType,
                rp.DiscountValue, rp.WeekendMultiplier, rp.MinNightsForLongStay,
                rp.LongStayDiscountPercentage, rp.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<RatePlanDto> CreateRatePlanAsync(UpsertRatePlanRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.RatePlans.AnyAsync(rp => rp.Code == code, cancellationToken))
            throw new ConflictException($"Rate plan code '{code}' already exists.");

        var entity = new RatePlan
        {
            Name = request.Name.Trim(),
            Code = code,
            Description = request.Description?.Trim(),
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            WeekendMultiplier = request.WeekendMultiplier,
            MinNightsForLongStay = request.MinNightsForLongStay,
            LongStayDiscountPercentage = request.LongStayDiscountPercentage,
            IsActive = request.IsActive
        };

        _dbContext.RatePlans.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new RatePlanDto(entity.Id, entity.Name, entity.Code, entity.Description, entity.DiscountType, entity.DiscountValue, entity.WeekendMultiplier, entity.MinNightsForLongStay, entity.LongStayDiscountPercentage, entity.IsActive);
    }

    public async Task<RatePlanDto> UpdateRatePlanAsync(int id, UpsertRatePlanRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.RatePlans.FirstOrDefaultAsync(rp => rp.Id == id, cancellationToken)
            ?? throw new NotFoundException("RatePlan", id);

        entity.Name = request.Name.Trim();
        entity.Code = request.Code.Trim().ToUpperInvariant();
        entity.Description = request.Description?.Trim();
        entity.DiscountType = request.DiscountType;
        entity.DiscountValue = request.DiscountValue;
        entity.WeekendMultiplier = request.WeekendMultiplier;
        entity.MinNightsForLongStay = request.MinNightsForLongStay;
        entity.LongStayDiscountPercentage = request.LongStayDiscountPercentage;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new RatePlanDto(entity.Id, entity.Name, entity.Code, entity.Description, entity.DiscountType, entity.DiscountValue, entity.WeekendMultiplier, entity.MinNightsForLongStay, entity.LongStayDiscountPercentage, entity.IsActive);
    }

    public async Task<IReadOnlyList<SeasonalRateDto>> GetSeasonalRatesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SeasonalRates
            .AsNoTracking()
            .Include(sr => sr.RoomType)
            .OrderBy(sr => sr.StartDate)
            .Select(sr => new SeasonalRateDto(
                sr.Id, sr.Name, sr.RoomTypeId, sr.RoomType != null ? sr.RoomType.Name : null,
                sr.StartDate, sr.EndDate, sr.Multiplier, sr.FixedOverridePrice, sr.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<SeasonalRateDto> CreateSeasonalRateAsync(UpsertSeasonalRateRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EndDate < request.StartDate)
            throw new BusinessRuleException("Seasonal rate end date must be on or after start date.");

        var entity = new SeasonalRate
        {
            Name = request.Name.Trim(),
            RoomTypeId = request.RoomTypeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Multiplier = request.Multiplier,
            FixedOverridePrice = request.FixedOverridePrice,
            IsActive = request.IsActive
        };

        _dbContext.SeasonalRates.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roomTypeName = request.RoomTypeId.HasValue
            ? await _dbContext.RoomTypes.Where(rt => rt.Id == request.RoomTypeId).Select(rt => rt.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new SeasonalRateDto(entity.Id, entity.Name, entity.RoomTypeId, roomTypeName, entity.StartDate, entity.EndDate, entity.Multiplier, entity.FixedOverridePrice, entity.IsActive);
    }

    public async Task<SeasonalRateDto> UpdateSeasonalRateAsync(int id, UpsertSeasonalRateRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.SeasonalRates.FirstOrDefaultAsync(sr => sr.Id == id, cancellationToken)
            ?? throw new NotFoundException("SeasonalRate", id);

        entity.Name = request.Name.Trim();
        entity.RoomTypeId = request.RoomTypeId;
        entity.StartDate = request.StartDate;
        entity.EndDate = request.EndDate;
        entity.Multiplier = request.Multiplier;
        entity.FixedOverridePrice = request.FixedOverridePrice;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var roomTypeName = request.RoomTypeId.HasValue
            ? await _dbContext.RoomTypes.Where(rt => rt.Id == request.RoomTypeId).Select(rt => rt.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new SeasonalRateDto(entity.Id, entity.Name, entity.RoomTypeId, roomTypeName, entity.StartDate, entity.EndDate, entity.Multiplier, entity.FixedOverridePrice, entity.IsActive);
    }

    public async Task<PriceQuoteDto> CalculateQuoteAsync(PriceQuoteRequest request, CancellationToken cancellationToken = default)
    {
        if (request.CheckOutDate <= request.CheckInDate)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        if (request.RoomIds.Count == 0)
            throw new BusinessRuleException("At least one room must be selected.");

        var rooms = await _dbContext.Rooms
            .AsNoTracking()
            .Where(r => request.RoomIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (rooms.Count != request.RoomIds.Distinct().Count())
            throw new NotFoundException("One or more selected rooms were not found.");

        RatePlan? ratePlan = null;
        if (request.RatePlanId.HasValue)
        {
            ratePlan = await _dbContext.RatePlans.AsNoTracking()
                .FirstOrDefaultAsync(rp => rp.Id == request.RatePlanId.Value && rp.IsActive, cancellationToken)
                ?? throw new NotFoundException("RatePlan", request.RatePlanId.Value);
        }

        var seasonalRates = await _dbContext.SeasonalRates
            .AsNoTracking()
            .Where(sr => sr.IsActive && sr.StartDate <= request.CheckOutDate && sr.EndDate >= request.CheckInDate)
            .ToListAsync(cancellationToken);

        var settings = await _dbContext.HotelSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var taxPercentage = settings?.TaxRatePercentage ?? 15.00m;

        var nights = request.CheckOutDate.DayNumber - request.CheckInDate.DayNumber;
        var breakdown = new List<DailyRateBreakdownDto>();
        decimal subTotal = 0m;
        decimal totalDiscount = 0m;

        foreach (var room in rooms)
        {
            for (var d = request.CheckInDate; d < request.CheckOutDate; d = d.AddDays(1))
            {
                var seasonal = seasonalRates
                    .Where(sr => sr.StartDate <= d && sr.EndDate >= d && (sr.RoomTypeId == null || sr.RoomTypeId == room.RoomTypeId))
                    .OrderByDescending(sr => sr.RoomTypeId.HasValue)
                    .FirstOrDefault();

                decimal baseRate = seasonal?.FixedOverridePrice ?? room.BasePrice;
                decimal multiplier = seasonal?.Multiplier ?? 1.00m;

                // Weekend multiplier (Friday/Saturday)
                var isWeekend = d.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
                if (isWeekend && ratePlan is not null && ratePlan.WeekendMultiplier != 1.00m)
                {
                    multiplier *= ratePlan.WeekendMultiplier;
                }
                else if (isWeekend && ratePlan is null)
                {
                    multiplier *= 1.15m; // standard 15% weekend adjustment when no custom rate plan overrides it
                }

                var grossNightly = Math.Round(baseRate * multiplier, 2);
                decimal nightDiscount = 0m;

                if (ratePlan is not null)
                {
                    if (ratePlan.DiscountType == DiscountType.Percentage && ratePlan.DiscountValue > 0)
                    {
                        nightDiscount += Math.Round(grossNightly * (ratePlan.DiscountValue / 100m), 2);
                    }
                    else if (ratePlan.DiscountType == DiscountType.FixedAmount && ratePlan.DiscountValue > 0)
                    {
                        nightDiscount += Math.Min(grossNightly, ratePlan.DiscountValue);
                    }

                    if (ratePlan.MinNightsForLongStay.HasValue && nights >= ratePlan.MinNightsForLongStay.Value && ratePlan.LongStayDiscountPercentage > 0)
                    {
                        nightDiscount += Math.Round((grossNightly - nightDiscount) * (ratePlan.LongStayDiscountPercentage / 100m), 2);
                    }
                }

                var finalNightly = Math.Max(0m, grossNightly - nightDiscount);
                subTotal += grossNightly;
                totalDiscount += nightDiscount;

                breakdown.Add(new DailyRateBreakdownDto(
                    room.Id,
                    room.RoomNumber,
                    d,
                    baseRate,
                    multiplier,
                    nightDiscount,
                    finalNightly));
            }
        }

        var taxable = Math.Max(0m, subTotal - totalDiscount);
        var taxAmount = Math.Round(taxable * (taxPercentage / 100m), 2);
        var totalAmount = taxable + taxAmount;

        return new PriceQuoteDto(nights, subTotal, totalDiscount, taxPercentage, taxAmount, totalAmount, breakdown);
    }
}
