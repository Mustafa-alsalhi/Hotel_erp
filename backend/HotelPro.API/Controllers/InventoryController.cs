using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.HrInventory;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryProcurementService _service;

    public InventoryController(IInventoryProcurementService service) => _service = service;

    [HttpGet("categories")]
    [HasPermission(PermissionsCatalog.Inventory.View)]
    public async Task<ActionResult<IReadOnlyList<InventoryCategoryDto>>> GetCategories(CancellationToken cancellationToken)
        => Ok(await _service.GetCategoriesAsync(cancellationToken));

    [HttpPost("categories")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<InventoryCategoryDto>> CreateCategory([FromBody] UpsertInventoryCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateCategoryAsync(request, cancellationToken));

    [HttpGet("items")]
    [HasPermission(PermissionsCatalog.Inventory.View)]
    public async Task<ActionResult<PagedResult<InventoryItemDto>>> GetItems([FromQuery] PaginationQuery query, [FromQuery] bool lowStockOnly = false, CancellationToken cancellationToken = default)
        => Ok(await _service.GetItemsAsync(query, lowStockOnly, cancellationToken));

    [HttpPost("items")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<InventoryItemDto>> CreateItem([FromBody] CreateInventoryItemRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateItemAsync(request, cancellationToken));

    [HttpPut("items/{id:int}")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<InventoryItemDto>> UpdateItem(int id, [FromBody] UpdateInventoryItemRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateItemAsync(id, request, cancellationToken));

    [HttpGet("transactions")]
    [HasPermission(PermissionsCatalog.Inventory.View)]
    public async Task<ActionResult<PagedResult<StockTransactionDto>>> GetTransactions([FromQuery] PaginationQuery query, [FromQuery] int? inventoryItemId, CancellationToken cancellationToken)
        => Ok(await _service.GetStockTransactionsAsync(query, inventoryItemId, cancellationToken));

    [HttpPost("transactions")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<StockTransactionDto>> RecordTransaction([FromBody] RecordStockTransactionRequest request, CancellationToken cancellationToken)
        => Ok(await _service.RecordStockTransactionAsync(request, cancellationToken));

    [HttpGet("suppliers")]
    [HasPermission(PermissionsCatalog.Inventory.View)]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> GetSuppliers(CancellationToken cancellationToken)
        => Ok(await _service.GetSuppliersAsync(cancellationToken));

    [HttpPost("suppliers")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<SupplierDto>> CreateSupplier([FromBody] UpsertSupplierRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreateSupplierAsync(request, cancellationToken));

    [HttpPut("suppliers/{id:int}")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<SupplierDto>> UpdateSupplier(int id, [FromBody] UpsertSupplierRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateSupplierAsync(id, request, cancellationToken));

    [HttpGet("purchase-orders")]
    [HasPermission(PermissionsCatalog.Inventory.View)]
    public async Task<ActionResult<PagedResult<PurchaseOrderDto>>> GetPurchaseOrders([FromQuery] PaginationQuery query, [FromQuery] PurchaseOrderStatus? status, CancellationToken cancellationToken)
        => Ok(await _service.GetPurchaseOrdersAsync(query, status, cancellationToken));

    [HttpPost("purchase-orders")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<PurchaseOrderDto>> CreatePurchaseOrder([FromBody] CreatePurchaseOrderRequest request, CancellationToken cancellationToken)
        => Ok(await _service.CreatePurchaseOrderAsync(request, cancellationToken));

    [HttpPost("purchase-orders/{id:int}/receive")]
    [HasPermission(PermissionsCatalog.Inventory.ManageInventory)]
    public async Task<ActionResult<PurchaseOrderDto>> ReceivePurchaseOrder(int id, CancellationToken cancellationToken)
        => Ok(await _service.ReceivePurchaseOrderAsync(id, cancellationToken));
}
