using System.Data;
using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.HrInventory;
using HotelPro.Domain.Entities.HrInventory;
using HotelPro.Domain.Entities.Notifications;
using HotelPro.Domain.Enums;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.HrInventory;

public class HrService : IHrService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public HrService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Code, d.Description, d.Employees.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _dbContext.Departments.AnyAsync(d => d.Code == code, cancellationToken))
            throw new ConflictException($"Department code '{code}' already exists.");

        var entity = new Department { Name = request.Name.Trim(), Code = code, Description = request.Description?.Trim() };
        _dbContext.Departments.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new DepartmentDto(entity.Id, entity.Name, entity.Code, entity.Description, 0);
    }

    public async Task<PagedResult<EmployeeDto>> GetEmployeesAsync(PaginationQuery query, int? departmentId = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Employees.AsNoTracking().Include(e => e.Department).AsQueryable();
        if (departmentId.HasValue) q = q.Where(e => e.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(e => e.FirstName.Contains(term) || e.LastName.Contains(term) || e.EmployeeCode.Contains(term) || e.Email.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(e => e.EmployeeCode)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(e => new EmployeeDto(e.Id, e.EmployeeCode, e.DepartmentId, e.Department.Name, e.FirstName, e.LastName, e.FullName, e.JobTitle, e.Email, e.Phone, e.HireDate, e.BaseSalary, e.Status))
            .ToListAsync(cancellationToken);

        return new PagedResult<EmployeeDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<EmployeeDto> CreateEmployeeAsync(UpsertEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var dept = await _dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, cancellationToken)
            ?? throw new NotFoundException("Department", request.DepartmentId);

        var entity = new Employee
        {
            EmployeeCode = request.EmployeeCode.Trim().ToUpperInvariant(),
            DepartmentId = dept.Id,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            HireDate = request.HireDate,
            BaseSalary = request.BaseSalary,
            Status = request.Status
        };

        _dbContext.Employees.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new EmployeeDto(entity.Id, entity.EmployeeCode, entity.DepartmentId, dept.Name, entity.FirstName, entity.LastName, entity.FullName, entity.JobTitle, entity.Email, entity.Phone, entity.HireDate, entity.BaseSalary, entity.Status);
    }

    public async Task<EmployeeDto> UpdateEmployeeAsync(int id, UpsertEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Employees.Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Employee", id);

        entity.DepartmentId = request.DepartmentId;
        entity.FirstName = request.FirstName.Trim();
        entity.LastName = request.LastName.Trim();
        entity.JobTitle = request.JobTitle.Trim();
        entity.Email = request.Email.Trim();
        entity.Phone = request.Phone.Trim();
        entity.HireDate = request.HireDate;
        entity.BaseSalary = request.BaseSalary;
        entity.Status = request.Status;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var deptName = await _dbContext.Departments.Where(d => d.Id == entity.DepartmentId).Select(d => d.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        return new EmployeeDto(entity.Id, entity.EmployeeCode, entity.DepartmentId, deptName, entity.FirstName, entity.LastName, entity.FullName, entity.JobTitle, entity.Email, entity.Phone, entity.HireDate, entity.BaseSalary, entity.Status);
    }

    public async Task<PagedResult<AttendanceRecordDto>> GetAttendanceAsync(PaginationQuery query, DateOnly? workDate = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.AttendanceRecords.AsNoTracking().Include(a => a.Employee).AsQueryable();
        if (workDate.HasValue) q = q.Where(a => a.WorkDate == workDate.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(a => a.WorkDate)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(a => new AttendanceRecordDto(a.Id, a.EmployeeId, a.Employee.FirstName + " " + a.Employee.LastName, a.WorkDate, a.ClockIn, a.ClockOut, a.Status, a.Notes))
            .ToListAsync(cancellationToken);

        return new PagedResult<AttendanceRecordDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<AttendanceRecordDto> RecordAttendanceAsync(RecordAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("Employee", request.EmployeeId);

        var record = await _dbContext.AttendanceRecords.FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.WorkDate == request.WorkDate, cancellationToken);
        if (record is null)
        {
            record = new AttendanceRecord
            {
                EmployeeId = request.EmployeeId,
                WorkDate = request.WorkDate
            };
            _dbContext.AttendanceRecords.Add(record);
        }

        record.ClockIn = request.ClockIn;
        record.ClockOut = request.ClockOut;
        record.Status = request.Status;
        record.Notes = request.Notes;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AttendanceRecordDto(record.Id, record.EmployeeId, employee.FullName, record.WorkDate, record.ClockIn, record.ClockOut, record.Status, record.Notes);
    }

    public async Task<PagedResult<LeaveRequestDto>> GetLeaveRequestsAsync(PaginationQuery query, LeaveRequestStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.LeaveRequests.AsNoTracking().Include(l => l.Employee).AsQueryable();
        if (status.HasValue) q = q.Where(l => l.Status == status.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(l => l.CreatedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(l => new LeaveRequestDto(l.Id, l.EmployeeId, l.Employee.FirstName + " " + l.Employee.LastName, l.LeaveType, l.StartDate, l.EndDate, l.Reason, l.Status, l.ReviewedAt, l.ReviewNotes))
            .ToListAsync(cancellationToken);

        return new PagedResult<LeaveRequestDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<LeaveRequestDto> CreateLeaveRequestAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EndDate < request.StartDate)
            throw new BusinessRuleException("Leave end date must be on or after start date.");

        var employee = await _dbContext.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("Employee", request.EmployeeId);

        var entity = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveType = request.LeaveType.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = request.Reason.Trim(),
            Status = LeaveRequestStatus.Pending
        };

        _dbContext.LeaveRequests.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LeaveRequestDto(entity.Id, entity.EmployeeId, employee.FullName, entity.LeaveType, entity.StartDate, entity.EndDate, entity.Reason, entity.Status, entity.ReviewedAt, entity.ReviewNotes);
    }

    public async Task<LeaveRequestDto> ReviewLeaveRequestAsync(int id, ReviewLeaveRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.LeaveRequests.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException("LeaveRequest", id);

        if (entity.Status != LeaveRequestStatus.Pending)
            throw new BusinessRuleException("Only pending leave requests can be reviewed.");

        entity.Status = request.Approve ? LeaveRequestStatus.Approved : LeaveRequestStatus.Rejected;
        entity.ReviewedByUserId = _currentUser.UserId;
        entity.ReviewedAt = DateTime.UtcNow;
        entity.ReviewNotes = request.ReviewNotes?.Trim();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LeaveRequestDto(entity.Id, entity.EmployeeId, entity.Employee.FullName, entity.LeaveType, entity.StartDate, entity.EndDate, entity.Reason, entity.Status, entity.ReviewedAt, entity.ReviewNotes);
    }
}

public class InventoryProcurementService : IInventoryProcurementService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public InventoryProcurementService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<InventoryCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new InventoryCategoryDto(c.Id, c.Name, c.Description, c.Items.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<InventoryCategoryDto> CreateCategoryAsync(UpsertInventoryCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new InventoryCategory { Name = request.Name.Trim(), Description = request.Description?.Trim() };
        _dbContext.InventoryCategories.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new InventoryCategoryDto(entity.Id, entity.Name, entity.Description, 0);
    }

    public async Task<PagedResult<InventoryItemDto>> GetItemsAsync(PaginationQuery query, bool lowStockOnly = false, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.InventoryItems.AsNoTracking().Include(i => i.InventoryCategory).AsQueryable();
        if (lowStockOnly) q = q.Where(i => i.QuantityOnHand <= i.MinimumStockLevel);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(i => i.Name.Contains(term) || i.Sku.Contains(term));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(i => i.Name)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(i => new InventoryItemDto(i.Id, i.Sku, i.Name, i.InventoryCategoryId, i.InventoryCategory.Name, i.Unit, i.QuantityOnHand, i.MinimumStockLevel, i.UnitCost, i.QuantityOnHand <= i.MinimumStockLevel))
            .ToListAsync(cancellationToken);

        return new PagedResult<InventoryItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<InventoryItemDto> CreateItemAsync(CreateInventoryItemRequest request, CancellationToken cancellationToken = default)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _dbContext.InventoryItems.AnyAsync(i => i.Sku == sku, cancellationToken))
            throw new ConflictException($"Inventory SKU '{sku}' already exists.");

        var cat = await _dbContext.InventoryCategories.FirstOrDefaultAsync(c => c.Id == request.InventoryCategoryId, cancellationToken)
            ?? throw new NotFoundException("InventoryCategory", request.InventoryCategoryId);

        var item = new InventoryItem
        {
            Sku = sku,
            Name = request.Name.Trim(),
            InventoryCategoryId = cat.Id,
            Unit = request.Unit.Trim(),
            QuantityOnHand = 0m,
            MinimumStockLevel = request.MinimumStockLevel,
            UnitCost = request.UnitCost
        };

        _dbContext.InventoryItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (request.InitialQuantity > 0)
        {
            await RecordStockTransactionAsync(new RecordStockTransactionRequest(item.Id, StockTransactionType.AdjustmentIn, request.InitialQuantity, "INIT", "Initial stock balance"), cancellationToken);
        }

        var refreshed = await _dbContext.InventoryItems.AsNoTracking().FirstAsync(i => i.Id == item.Id, cancellationToken);
        return new InventoryItemDto(refreshed.Id, refreshed.Sku, refreshed.Name, refreshed.InventoryCategoryId, cat.Name, refreshed.Unit, refreshed.QuantityOnHand, refreshed.MinimumStockLevel, refreshed.UnitCost, refreshed.QuantityOnHand <= refreshed.MinimumStockLevel);
    }

    public async Task<InventoryItemDto> UpdateItemAsync(int id, UpdateInventoryItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.InventoryItems.Include(i => i.InventoryCategory).FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("InventoryItem", id);

        item.Name = request.Name.Trim();
        item.InventoryCategoryId = request.InventoryCategoryId;
        item.Unit = request.Unit.Trim();
        item.MinimumStockLevel = request.MinimumStockLevel;
        item.UnitCost = request.UnitCost;
        item.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var catName = await _dbContext.InventoryCategories.Where(c => c.Id == item.InventoryCategoryId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        return new InventoryItemDto(item.Id, item.Sku, item.Name, item.InventoryCategoryId, catName, item.Unit, item.QuantityOnHand, item.MinimumStockLevel, item.UnitCost, item.QuantityOnHand <= item.MinimumStockLevel);
    }

    public async Task<PagedResult<StockTransactionDto>> GetStockTransactionsAsync(PaginationQuery query, int? inventoryItemId = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.StockTransactions.AsNoTracking().Include(t => t.InventoryItem).AsQueryable();
        if (inventoryItemId.HasValue) q = q.Where(t => t.InventoryItemId == inventoryItemId.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(t => t.TransactionDate)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .Select(t => new StockTransactionDto(t.Id, t.InventoryItemId, t.InventoryItem.Name, t.InventoryItem.Sku, t.TransactionType, t.Quantity, t.QuantityBefore, t.QuantityAfter, t.Reference, t.Notes, t.TransactionDate))
            .ToListAsync(cancellationToken);

        return new PagedResult<StockTransactionDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<StockTransactionDto> RecordStockTransactionAsync(RecordStockTransactionRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Quantity <= 0)
            throw new BusinessRuleException("Transaction quantity must be greater than zero.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var item = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.Id == request.InventoryItemId, cancellationToken)
            ?? throw new NotFoundException("InventoryItem", request.InventoryItemId);

        var before = item.QuantityOnHand;
        var isOutgoing = request.TransactionType is StockTransactionType.Usage or StockTransactionType.AdjustmentOut;

        if (isOutgoing && before < request.Quantity)
            throw new BusinessRuleException($"Insufficient stock for '{item.Name}'. Available: {before} {item.Unit}, Requested: {request.Quantity} {item.Unit}.");

        var after = isOutgoing ? before - request.Quantity : before + request.Quantity;
        item.QuantityOnHand = after;
        item.UpdatedAt = DateTime.UtcNow;

        var tx = new StockTransaction
        {
            InventoryItemId = item.Id,
            TransactionType = request.TransactionType,
            Quantity = request.Quantity,
            QuantityBefore = before,
            QuantityAfter = after,
            PerformedByUserId = _currentUser.UserId ?? 0,
            Reference = request.Reference?.Trim(),
            Notes = request.Notes?.Trim(),
            TransactionDate = DateTime.UtcNow
        };

        _dbContext.StockTransactions.Add(tx);

        if (after <= item.MinimumStockLevel)
        {
            _dbContext.Notifications.Add(new Notification
            {
                TargetRole = "HotelManager",
                Type = NotificationType.LowStock,
                Title = "Low Stock Alert",
                Message = $"Item '{item.Name}' ({item.Sku}) is low on stock: {after} {item.Unit} remaining (min: {item.MinimumStockLevel}).",
                LinkUrl = "/inventory"
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new StockTransactionDto(tx.Id, item.Id, item.Name, item.Sku, tx.TransactionType, tx.Quantity, tx.QuantityBefore, tx.QuantityAfter, tx.Reference, tx.Notes, tx.TransactionDate);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Suppliers
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto(s.Id, s.Name, s.ContactPerson, s.Email, s.Phone, s.Address, s.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<SupplierDto> CreateSupplierAsync(UpsertSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new Supplier
        {
            Name = request.Name.Trim(),
            ContactPerson = request.ContactPerson?.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Address = request.Address?.Trim(),
            IsActive = request.IsActive
        };
        _dbContext.Suppliers.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new SupplierDto(entity.Id, entity.Name, entity.ContactPerson, entity.Email, entity.Phone, entity.Address, entity.IsActive);
    }

    public async Task<SupplierDto> UpdateSupplierAsync(int id, UpsertSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("Supplier", id);

        entity.Name = request.Name.Trim();
        entity.ContactPerson = request.ContactPerson?.Trim();
        entity.Email = request.Email.Trim();
        entity.Phone = request.Phone.Trim();
        entity.Address = request.Address?.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new SupplierDto(entity.Id, entity.Name, entity.ContactPerson, entity.Email, entity.Phone, entity.Address, entity.IsActive);
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetPurchaseOrdersAsync(PaginationQuery query, PurchaseOrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .AsQueryable();

        if (status.HasValue) q = q.Where(p => p.Status == status.Value);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(p => p.OrderDate)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PurchaseOrderDto>
        {
            Items = items.Select(MapPoToDto).ToList(),
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<PurchaseOrderDto> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
            throw new BusinessRuleException("Purchase order must contain at least one item.");

        var supplier = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new NotFoundException("Supplier", request.SupplierId);

        var po = new PurchaseOrder
        {
            OrderNumber = $"PO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SupplierId = supplier.Id,
            OrderDate = request.OrderDate,
            ExpectedDeliveryDate = request.ExpectedDeliveryDate,
            Status = PurchaseOrderStatus.Approved,
            Notes = request.Notes?.Trim()
        };

        decimal total = 0m;
        foreach (var line in request.Items)
        {
            var lineTotal = Math.Round(line.QuantityOrdered * line.UnitPrice, 2);
            total += lineTotal;
            po.Items.Add(new PurchaseOrderItem
            {
                InventoryItemId = line.InventoryItemId,
                QuantityOrdered = line.QuantityOrdered,
                QuantityReceived = 0m,
                UnitPrice = line.UnitPrice,
                LineTotal = lineTotal
            });
        }

        po.TotalAmount = total;
        _dbContext.PurchaseOrders.Add(po);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .FirstAsync(p => p.Id == po.Id, cancellationToken);

        return MapPoToDto(loaded);
    }

    public async Task<PurchaseOrderDto> ReceivePurchaseOrderAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var po = await _dbContext.PurchaseOrders
            .Include(p => p.Supplier)
            .Include(p => p.Items).ThenInclude(i => i.InventoryItem)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("PurchaseOrder", id);

        if (po.Status is PurchaseOrderStatus.Received or PurchaseOrderStatus.Cancelled)
            throw new BusinessRuleException($"Cannot receive a purchase order in '{po.Status}' status.");

        var now = DateTime.UtcNow;
        po.Status = PurchaseOrderStatus.Received;
        po.ReceivedAt = now;
        po.UpdatedAt = now;

        foreach (var line in po.Items)
        {
            var before = line.InventoryItem.QuantityOnHand;
            var after = before + line.QuantityOrdered;
            line.QuantityReceived = line.QuantityOrdered;
            line.InventoryItem.QuantityOnHand = after;
            line.InventoryItem.UnitCost = line.UnitPrice;
            line.InventoryItem.UpdatedAt = now;

            _dbContext.StockTransactions.Add(new StockTransaction
            {
                InventoryItemId = line.InventoryItemId,
                TransactionType = StockTransactionType.PurchaseReceipt,
                Quantity = line.QuantityOrdered,
                QuantityBefore = before,
                QuantityAfter = after,
                PurchaseOrderId = po.Id,
                PerformedByUserId = _currentUser.UserId ?? 0,
                Reference = po.OrderNumber,
                Notes = $"Received from {po.Supplier.Name}",
                TransactionDate = now
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapPoToDto(po);
    }

    private static PurchaseOrderDto MapPoToDto(PurchaseOrder po) => new(
        po.Id, po.OrderNumber, po.SupplierId, po.Supplier?.Name ?? string.Empty,
        po.OrderDate, po.ExpectedDeliveryDate, po.Status, po.TotalAmount, po.Notes, po.ReceivedAt,
        po.Items.Select(i => new PurchaseOrderItemDto(i.Id, i.InventoryItemId, i.InventoryItem?.Name ?? string.Empty, i.QuantityOrdered, i.QuantityReceived, i.UnitPrice, i.LineTotal)).ToList());
}
