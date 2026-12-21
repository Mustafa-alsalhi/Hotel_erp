using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Finance;
using HotelPro.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FinanceController : ControllerBase
{
    private readonly IFinanceService _financeService;

    public FinanceController(IFinanceService financeService) => _financeService = financeService;

    [HttpGet("summary")]
    [HasPermission(PermissionsCatalog.Expenses.View)]
    public async Task<ActionResult<FinancialSummaryDto>> GetSummary([FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken cancellationToken)
        => Ok(await _financeService.GetFinancialSummaryAsync(fromDate, toDate, cancellationToken));

    [HttpGet("expense-categories")]
    [HasPermission(PermissionsCatalog.Expenses.View)]
    public async Task<ActionResult<IReadOnlyList<ExpenseCategoryDto>>> GetCategories(CancellationToken cancellationToken)
        => Ok(await _financeService.GetExpenseCategoriesAsync(cancellationToken));

    [HttpPost("expense-categories")]
    [HasPermission(PermissionsCatalog.Expenses.Create)]
    public async Task<ActionResult<ExpenseCategoryDto>> CreateCategory([FromBody] UpsertExpenseCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await _financeService.CreateExpenseCategoryAsync(request, cancellationToken));

    [HttpGet("expenses")]
    [HasPermission(PermissionsCatalog.Expenses.View)]
    public async Task<ActionResult<PagedResult<ExpenseDto>>> GetExpenses([FromQuery] PaginationQuery query, [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken cancellationToken)
        => Ok(await _financeService.GetExpensesAsync(query, fromDate, toDate, cancellationToken));

    [HttpPost("expenses")]
    [HasPermission(PermissionsCatalog.Expenses.Create)]
    public async Task<ActionResult<ExpenseDto>> CreateExpense([FromBody] UpsertExpenseRequest request, CancellationToken cancellationToken)
        => Ok(await _financeService.CreateExpenseAsync(request, cancellationToken));

    [HttpPut("expenses/{id:int}")]
    [HasPermission(PermissionsCatalog.Expenses.Update)]
    public async Task<ActionResult<ExpenseDto>> UpdateExpense(int id, [FromBody] UpsertExpenseRequest request, CancellationToken cancellationToken)
        => Ok(await _financeService.UpdateExpenseAsync(id, request, cancellationToken));

    [HttpPost("expenses/{id:int}/approve")]
    [HasPermission(PermissionsCatalog.Expenses.Approve)]
    public async Task<ActionResult<ExpenseDto>> ApproveExpense(int id, CancellationToken cancellationToken)
        => Ok(await _financeService.ApproveExpenseAsync(id, cancellationToken));
}
