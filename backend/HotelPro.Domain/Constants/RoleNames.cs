namespace HotelPro.Domain.Constants;

public static class RoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string HotelManager = "HotelManager";
    public const string Receptionist = "Receptionist";
    public const string Accountant = "Accountant";
    public const string HousekeepingSupervisor = "HousekeepingSupervisor";
    public const string HousekeepingStaff = "HousekeepingStaff";
    public const string MaintenanceManager = "MaintenanceManager";
    public const string MaintenanceTechnician = "MaintenanceTechnician";
    public const string ServiceStaff = "ServiceStaff";

    public static readonly IReadOnlyList<string> All =
    [
        SuperAdmin,
        HotelManager,
        Receptionist,
        Accountant,
        HousekeepingSupervisor,
        HousekeepingStaff,
        MaintenanceManager,
        MaintenanceTechnician,
        ServiceStaff
    ];
}
