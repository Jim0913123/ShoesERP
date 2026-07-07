namespace RedondoMvcapp.Security;

public static class AppRoles
{
    public const string Admin = "Super Admin";
    public const string WarehouseManager = "Admin";
    public const string InventoryStaff = "Inventory Staff";
    public const string DispatchStaff = "Dispatch Staff";
    public const string Auditor = "Auditor";
}

public static class AppPolicies
{
    public const string ManageEverything = "ManageEverything";
    public const string ViewInventory = "ViewInventory";
    public const string ManageInventory = "ManageInventory";
    public const string ManageLocations = "ManageLocations";
    public const string ManageAdjustments = "ManageAdjustments";
    public const string ApproveAdjustments = "ApproveAdjustments";
    public const string ManageCycleCounts = "ManageCycleCounts";
    public const string ApproveCycleCounts = "ApproveCycleCounts";
    public const string ViewStock = "ViewStock";
    public const string ViewAuditLog = "ViewAuditLog";
    public const string ProcessStock = "ProcessStock";
    public const string ViewDispatch = "ViewDispatch";
    public const string RequestDispatch = "RequestDispatch";
    public const string ManageDispatch = "ManageDispatch";
    public const string ViewReports = "ViewReports";
}
