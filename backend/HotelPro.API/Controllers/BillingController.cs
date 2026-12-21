using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Finance;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;

    public BillingController(IBillingService billingService) => _billingService = billingService;

    [HttpGet("invoices")]
    [HasPermission(PermissionsCatalog.Invoices.View)]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetInvoices(
        [FromQuery] PaginationQuery query,
        [FromQuery] InvoiceStatus? status,
        CancellationToken cancellationToken)
        => Ok(await _billingService.GetInvoicesAsync(query, status, cancellationToken));

    [HttpGet("invoices/{id:int}")]
    [HasPermission(PermissionsCatalog.Invoices.View)]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(int id, CancellationToken cancellationToken)
        => Ok(await _billingService.GetInvoiceByIdAsync(id, cancellationToken));

    [HttpPost("invoices/{id:int}/items")]
    [HasPermission(PermissionsCatalog.Invoices.Update)]
    public async Task<ActionResult<InvoiceDto>> AddItem(int id, [FromBody] AddInvoiceItemRequest request, CancellationToken cancellationToken)
        => Ok(await _billingService.AddInvoiceItemAsync(id, request, cancellationToken));

    [HttpGet("payments")]
    [HasPermission(PermissionsCatalog.Payments.View)]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetPayments([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
        => Ok(await _billingService.GetPaymentsAsync(query, cancellationToken));

    [HttpPost("payments")]
    [HasPermission(PermissionsCatalog.Payments.ManagePayments)]
    public async Task<ActionResult<PaymentDto>> RecordPayment([FromBody] RecordPaymentRequest request, CancellationToken cancellationToken)
        => Ok(await _billingService.RecordPaymentAsync(request, cancellationToken));

    [HttpPost("payments/{id:int}/reverse")]
    [HasPermission(PermissionsCatalog.Payments.ReversePayments)]
    public async Task<ActionResult<PaymentDto>> ReversePayment(int id, [FromBody] ReversePaymentRequest request, CancellationToken cancellationToken)
        => Ok(await _billingService.ReversePaymentAsync(id, request, cancellationToken));
}
