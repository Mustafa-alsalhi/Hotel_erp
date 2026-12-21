using HotelPro.API.Authorization;
using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.HrInventory;
using HotelPro.Domain.Constants;
using HotelPro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HotelPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HrController : ControllerBase
{
    private readonly IHrService _hrService;

    public HrController(IHrService hrService) => _hrService = hrService;

    [HttpGet("departments")]
    [HasPermission(PermissionsCatalog.Employees.View)]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetDepartments(CancellationToken cancellationToken)
        => Ok(await _hrService.GetDepartmentsAsync(cancellationToken));

    [HttpPost("departments")]
    [HasPermission(PermissionsCatalog.Employees.ManageEmployees)]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment([FromBody] UpsertDepartmentRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.CreateDepartmentAsync(request, cancellationToken));

    [HttpGet("employees")]
    [HasPermission(PermissionsCatalog.Employees.View)]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetEmployees([FromQuery] PaginationQuery query, [FromQuery] int? departmentId, CancellationToken cancellationToken)
        => Ok(await _hrService.GetEmployeesAsync(query, departmentId, cancellationToken));

    [HttpPost("employees")]
    [HasPermission(PermissionsCatalog.Employees.ManageEmployees)]
    public async Task<ActionResult<EmployeeDto>> CreateEmployee([FromBody] UpsertEmployeeRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.CreateEmployeeAsync(request, cancellationToken));

    [HttpPut("employees/{id:int}")]
    [HasPermission(PermissionsCatalog.Employees.ManageEmployees)]
    public async Task<ActionResult<EmployeeDto>> UpdateEmployee(int id, [FromBody] UpsertEmployeeRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.UpdateEmployeeAsync(id, request, cancellationToken));

    [HttpGet("attendance")]
    [HasPermission(PermissionsCatalog.Employees.View)]
    public async Task<ActionResult<PagedResult<AttendanceRecordDto>>> GetAttendance([FromQuery] PaginationQuery query, [FromQuery] DateOnly? workDate, CancellationToken cancellationToken)
        => Ok(await _hrService.GetAttendanceAsync(query, workDate, cancellationToken));

    [HttpPost("attendance")]
    [HasPermission(PermissionsCatalog.Employees.ManageEmployees)]
    public async Task<ActionResult<AttendanceRecordDto>> RecordAttendance([FromBody] RecordAttendanceRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.RecordAttendanceAsync(request, cancellationToken));

    [HttpGet("leaves")]
    [HasPermission(PermissionsCatalog.Employees.View)]
    public async Task<ActionResult<PagedResult<LeaveRequestDto>>> GetLeaves([FromQuery] PaginationQuery query, [FromQuery] LeaveRequestStatus? status, CancellationToken cancellationToken)
        => Ok(await _hrService.GetLeaveRequestsAsync(query, status, cancellationToken));

    [HttpPost("leaves")]
    [HasPermission(PermissionsCatalog.Employees.View)]
    public async Task<ActionResult<LeaveRequestDto>> CreateLeave([FromBody] CreateLeaveRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.CreateLeaveRequestAsync(request, cancellationToken));

    [HttpPost("leaves/{id:int}/review")]
    [HasPermission(PermissionsCatalog.Employees.Approve)]
    public async Task<ActionResult<LeaveRequestDto>> ReviewLeave(int id, [FromBody] ReviewLeaveRequest request, CancellationToken cancellationToken)
        => Ok(await _hrService.ReviewLeaveRequestAsync(id, request, cancellationToken));
}
