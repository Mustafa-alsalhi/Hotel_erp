using HotelPro.API.Authorization;
using HotelPro.Application.Features.Reservations;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PricingController : ControllerBase
{
    private readonly IPricingService _pricingService;

    public PricingController(IPricingService pricingService) => _pricingService = pricingService;

    [HttpGet("rate-plans")]
    [HasPermission(PermissionsCatalog.Pricing.View)]
    public async Task<ActionResult<IReadOnlyList<RatePlanDto>>> GetRatePlans(CancellationToken cancellationToken)
        => Ok(await _pricingService.GetRatePlansAsync(cancellationToken));

    [HttpPost("rate-plans")]
    [HasPermission(PermissionsCatalog.Pricing.Create)]
    public async Task<ActionResult<RatePlanDto>> CreateRatePlan([FromBody] UpsertRatePlanRequest request, CancellationToken cancellationToken)
        => Ok(await _pricingService.CreateRatePlanAsync(request, cancellationToken));

    [HttpPut("rate-plans/{id:int}")]
    [HasPermission(PermissionsCatalog.Pricing.Update)]
    public async Task<ActionResult<RatePlanDto>> UpdateRatePlan(int id, [FromBody] UpsertRatePlanRequest request, CancellationToken cancellationToken)
        => Ok(await _pricingService.UpdateRatePlanAsync(id, request, cancellationToken));

    [HttpGet("seasonal-rates")]
    [HasPermission(PermissionsCatalog.Pricing.View)]
    public async Task<ActionResult<IReadOnlyList<SeasonalRateDto>>> GetSeasonalRates(CancellationToken cancellationToken)
        => Ok(await _pricingService.GetSeasonalRatesAsync(cancellationToken));

    [HttpPost("seasonal-rates")]
    [HasPermission(PermissionsCatalog.Pricing.Create)]
    public async Task<ActionResult<SeasonalRateDto>> CreateSeasonalRate([FromBody] UpsertSeasonalRateRequest request, CancellationToken cancellationToken)
        => Ok(await _pricingService.CreateSeasonalRateAsync(request, cancellationToken));

    [HttpPut("seasonal-rates/{id:int}")]
    [HasPermission(PermissionsCatalog.Pricing.Update)]
    public async Task<ActionResult<SeasonalRateDto>> UpdateSeasonalRate(int id, [FromBody] UpsertSeasonalRateRequest request, CancellationToken cancellationToken)
        => Ok(await _pricingService.UpdateSeasonalRateAsync(id, request, cancellationToken));

    [HttpPost("quote")]
    [HasPermission(PermissionsCatalog.Reservations.View)]
    public async Task<ActionResult<PriceQuoteDto>> CalculateQuote([FromBody] PriceQuoteRequest request, CancellationToken cancellationToken)
        => Ok(await _pricingService.CalculateQuoteAsync(request, cancellationToken));
}
