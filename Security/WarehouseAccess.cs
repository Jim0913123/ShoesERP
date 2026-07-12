using System.Security.Claims;
using RedondoMvcapp.Models;

namespace RedondoMvcapp.Security;

public static class WarehouseAccess
{
    public const string WarehouseClaimType = "warehouse_id";

    public static bool IsGlobalAdmin(ClaimsPrincipal user)
    {
        return user.IsInRole(AppRoles.Admin);
    }

    public static string? GetAssignedWarehouse(ClaimsPrincipal user)
    {
        return IsGlobalAdmin(user)
            ? null
            : user.FindFirstValue(WarehouseClaimType);
    }

    public static bool IsWarehouseScoped(ClaimsPrincipal user, out string warehouse)
    {
        warehouse = GetAssignedWarehouse(user) ?? string.Empty;
        return !IsGlobalAdmin(user) && !string.IsNullOrWhiteSpace(warehouse);
    }

    public static bool CanAccessWarehouse(ClaimsPrincipal user, string? warehouse)
    {
        if (IsGlobalAdmin(user))
        {
            return true;
        }

        var assignedWarehouse = GetAssignedWarehouse(user);
        return !string.IsNullOrWhiteSpace(assignedWarehouse) &&
            string.Equals(assignedWarehouse, warehouse, StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanAccessLocation(ClaimsPrincipal user, StockLocation? location)
    {
        if (IsGlobalAdmin(user))
        {
            return true;
        }

        if (location is null)
        {
            // Allow warehouse-scoped users to view dispatches that have not been tied to a specific stock location.
            return true;
        }

        var assignedWarehouse = GetAssignedWarehouse(user);
        return !string.IsNullOrWhiteSpace(assignedWarehouse) &&
            (string.Equals(assignedWarehouse, location.Warehouse, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(assignedWarehouse, location.Zone, StringComparison.OrdinalIgnoreCase));
    }

    public static IQueryable<StockLocation> ApplyToLocations(IQueryable<StockLocation> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(location => location.Warehouse == warehouse || location.Zone == warehouse)
            : query;
    }

    public static IQueryable<ItemStockLocation> ApplyToItemStockLocations(IQueryable<ItemStockLocation> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(stock => stock.StockLocation != null &&
                (stock.StockLocation.Warehouse == warehouse || stock.StockLocation.Zone == warehouse))
            : query;
    }

    public static IQueryable<StockMovement> ApplyToMovements(IQueryable<StockMovement> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(movement =>
                (movement.StockLocation != null && (movement.StockLocation.Warehouse == warehouse || movement.StockLocation.Zone == warehouse)) ||
                (movement.PreviousStockLocation != null && (movement.PreviousStockLocation.Warehouse == warehouse || movement.PreviousStockLocation.Zone == warehouse)) ||
                (movement.ExpectedStockLocation != null && (movement.ExpectedStockLocation.Warehouse == warehouse || movement.ExpectedStockLocation.Zone == warehouse)))
            : query;
    }

    public static IQueryable<Dispatch> ApplyToDispatches(IQueryable<Dispatch> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(dispatch => dispatch.StockLocation == null ||
                (dispatch.StockLocation.Warehouse == warehouse || dispatch.StockLocation.Zone == warehouse))
            : query;
    }

    public static IQueryable<InventoryAdjustment> ApplyToAdjustments(IQueryable<InventoryAdjustment> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(adjustment => adjustment.StockLocation != null &&
                (adjustment.StockLocation.Warehouse == warehouse || adjustment.StockLocation.Zone == warehouse))
            : query;
    }

    public static IQueryable<CycleCount> ApplyToCycleCounts(IQueryable<CycleCount> query, ClaimsPrincipal user)
    {
        return IsWarehouseScoped(user, out var warehouse)
            ? query.Where(count =>
                count.Warehouse == warehouse ||
                (count.StockLocation != null && count.StockLocation.Warehouse == warehouse) ||
                count.Items.Any(row => row.StockLocation != null && row.StockLocation.Warehouse == warehouse))
            : query;
    }
}
