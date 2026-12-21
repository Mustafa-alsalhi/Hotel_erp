namespace HotelPro.Domain.Constants;

public record PermissionDefinition(string Code, string Module, string Description);

public static class PermissionsCatalog
{
    public static class Dashboard
    {
        public const string View = "Dashboard.View";
        public const string ViewFinance = "Dashboard.ViewFinance";
    }

    public static class Settings
    {
        public const string View = "Settings.View";
        public const string ManageSettings = "Settings.ManageSettings";
    }

    public static class Rooms
    {
        public const string View = "Rooms.View";
        public const string Create = "Rooms.Create";
        public const string Update = "Rooms.Update";
        public const string Delete = "Rooms.Delete";
        public const string ManageStatus = "Rooms.ManageStatus";
    }

    public static class RoomTypes
    {
        public const string View = "RoomTypes.View";
        public const string Create = "RoomTypes.Create";
        public const string Update = "RoomTypes.Update";
        public const string Delete = "RoomTypes.Delete";
    }

    public static class Guests
    {
        public const string View = "Guests.View";
        public const string Create = "Guests.Create";
        public const string Update = "Guests.Update";
        public const string Delete = "Guests.Delete";
        public const string ViewSensitive = "Guests.ViewSensitive";
    }

    public static class Pricing
    {
        public const string View = "Pricing.View";
        public const string Create = "Pricing.Create";
        public const string Update = "Pricing.Update";
        public const string Delete = "Pricing.Delete";
    }

    public static class Reservations
    {
        public const string View = "Reservations.View";
        public const string Create = "Reservations.Create";
        public const string Update = "Reservations.Update";
        public const string Cancel = "Reservations.Cancel";
        public const string CheckIn = "Reservations.CheckIn";
        public const string CheckOut = "Reservations.CheckOut";
    }

    public static class GuestServices
    {
        public const string View = "GuestServices.View";
        public const string Create = "GuestServices.Create";
        public const string Update = "GuestServices.Update";
        public const string Assign = "GuestServices.Assign";
        public const string Delete = "GuestServices.Delete";
    }

    public static class Housekeeping
    {
        public const string View = "Housekeeping.View";
        public const string Create = "Housekeeping.Create";
        public const string Update = "Housekeeping.Update";
        public const string Assign = "Housekeeping.Assign";
        public const string Cancel = "Housekeeping.Cancel";
    }

    public static class Maintenance
    {
        public const string View = "Maintenance.View";
        public const string Create = "Maintenance.Create";
        public const string Update = "Maintenance.Update";
        public const string Assign = "Maintenance.Assign";
        public const string Approve = "Maintenance.Approve";
    }

    public static class Invoices
    {
        public const string View = "Invoices.View";
        public const string Create = "Invoices.Create";
        public const string Update = "Invoices.Update";
        public const string Cancel = "Invoices.Cancel";
    }

    public static class Payments
    {
        public const string View = "Payments.View";
        public const string ManagePayments = "Payments.ManagePayments";
        public const string ReversePayments = "Payments.ReversePayments";
    }

    public static class Expenses
    {
        public const string View = "Expenses.View";
        public const string Create = "Expenses.Create";
        public const string Update = "Expenses.Update";
        public const string Delete = "Expenses.Delete";
        public const string Approve = "Expenses.Approve";
    }

    public static class Employees
    {
        public const string View = "Employees.View";
        public const string ManageEmployees = "Employees.ManageEmployees";
        public const string Approve = "Employees.Approve";
        public const string Reject = "Employees.Reject";
    }

    public static class Inventory
    {
        public const string View = "Inventory.View";
        public const string ManageInventory = "Inventory.ManageInventory";
        public const string Approve = "Inventory.Approve";
    }

    public static class Reports
    {
        public const string ViewReports = "Reports.ViewReports";
        public const string ExportReports = "Reports.ExportReports";
    }

    public static class Users
    {
        public const string View = "Users.View";
        public const string ManageUsers = "Users.ManageUsers";
        public const string ManageRoles = "Users.ManageRoles";
        public const string ManagePermissions = "Users.ManagePermissions";
        public const string ViewAuditLogs = "Users.ViewAuditLogs";
    }

    public static class Notifications
    {
        public const string View = "Notifications.View";
    }

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Dashboard.View, "Dashboard", "View executive dashboard"),
        new(Dashboard.ViewFinance, "Dashboard", "View financial KPIs on dashboard"),
        new(Settings.View, "Settings", "View hotel settings"),
        new(Settings.ManageSettings, "Settings", "Update hotel settings"),
        new(Rooms.View, "Rooms", "View rooms and floor map"),
        new(Rooms.Create, "Rooms", "Create rooms"),
        new(Rooms.Update, "Rooms", "Update rooms"),
        new(Rooms.Delete, "Rooms", "Delete rooms"),
        new(Rooms.ManageStatus, "Rooms", "Change room operational status"),
        new(RoomTypes.View, "RoomTypes", "View room types"),
        new(RoomTypes.Create, "RoomTypes", "Create room types"),
        new(RoomTypes.Update, "RoomTypes", "Update room types"),
        new(RoomTypes.Delete, "RoomTypes", "Delete room types"),
        new(Guests.View, "Guests", "View guest profiles"),
        new(Guests.Create, "Guests", "Create guest profiles"),
        new(Guests.Update, "Guests", "Update guest profiles"),
        new(Guests.Delete, "Guests", "Delete guest profiles"),
        new(Guests.ViewSensitive, "Guests", "View guest identity documents"),
        new(Pricing.View, "Pricing", "View rate plans and seasonal pricing"),
        new(Pricing.Create, "Pricing", "Create rate plans and seasonal rates"),
        new(Pricing.Update, "Pricing", "Update rate plans and seasonal rates"),
        new(Pricing.Delete, "Pricing", "Delete rate plans and seasonal rates"),
        new(Reservations.View, "Reservations", "View reservations and calendar"),
        new(Reservations.Create, "Reservations", "Create reservations"),
        new(Reservations.Update, "Reservations", "Modify reservations"),
        new(Reservations.Cancel, "Reservations", "Cancel reservations"),
        new(Reservations.CheckIn, "Reservations", "Perform guest check-in"),
        new(Reservations.CheckOut, "Reservations", "Perform guest check-out"),
        new(GuestServices.View, "GuestServices", "View guest services and requests"),
        new(GuestServices.Create, "GuestServices", "Create guest service requests"),
        new(GuestServices.Update, "GuestServices", "Update guest service catalog or requests"),
        new(GuestServices.Assign, "GuestServices", "Assign staff to service requests"),
        new(GuestServices.Delete, "GuestServices", "Delete guest services"),
        new(Housekeeping.View, "Housekeeping", "View housekeeping tasks"),
        new(Housekeeping.Create, "Housekeeping", "Create housekeeping tasks"),
        new(Housekeeping.Update, "Housekeeping", "Update housekeeping task progress"),
        new(Housekeeping.Assign, "Housekeeping", "Assign housekeeping staff"),
        new(Housekeeping.Cancel, "Housekeeping", "Cancel housekeeping tasks"),
        new(Maintenance.View, "Maintenance", "View maintenance requests"),
        new(Maintenance.Create, "Maintenance", "Create maintenance requests"),
        new(Maintenance.Update, "Maintenance", "Update maintenance progress"),
        new(Maintenance.Assign, "Maintenance", "Assign maintenance technicians"),
        new(Maintenance.Approve, "Maintenance", "Approve and close maintenance requests"),
        new(Invoices.View, "Invoices", "View invoices"),
        new(Invoices.Create, "Invoices", "Create invoices"),
        new(Invoices.Update, "Invoices", "Update invoices"),
        new(Invoices.Cancel, "Invoices", "Cancel invoices"),
        new(Payments.View, "Payments", "View payments"),
        new(Payments.ManagePayments, "Payments", "Record payments"),
        new(Payments.ReversePayments, "Payments", "Reverse recorded payments"),
        new(Expenses.View, "Expenses", "View expenses and financial summaries"),
        new(Expenses.Create, "Expenses", "Record expenses"),
        new(Expenses.Update, "Expenses", "Update expenses"),
        new(Expenses.Delete, "Expenses", "Delete expenses"),
        new(Expenses.Approve, "Expenses", "Approve expenses"),
        new(Employees.View, "Employees", "View employees, attendance, and leaves"),
        new(Employees.ManageEmployees, "Employees", "Manage employees and departments"),
        new(Employees.Approve, "Employees", "Approve leave requests"),
        new(Employees.Reject, "Employees", "Reject leave requests"),
        new(Inventory.View, "Inventory", "View inventory, suppliers, and purchase orders"),
        new(Inventory.ManageInventory, "Inventory", "Manage inventory, stock, and procurement"),
        new(Inventory.Approve, "Inventory", "Approve purchase orders"),
        new(Reports.ViewReports, "Reports", "View operational and financial reports"),
        new(Reports.ExportReports, "Reports", "Export reports to CSV"),
        new(Users.View, "Users", "View system users and roles"),
        new(Users.ManageUsers, "Users", "Create, update, and lock users"),
        new(Users.ManageRoles, "Users", "Manage roles"),
        new(Users.ManagePermissions, "Users", "Assign permissions to roles"),
        new(Users.ViewAuditLogs, "Users", "View system audit logs"),
        new(Notifications.View, "Notifications", "View notifications")
    ];
}
