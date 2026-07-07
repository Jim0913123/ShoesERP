namespace RedondoMvcapp.Models;

public class DashboardViewModel
{
    public int TotalItemTypes { get; set; }

    public int TotalShoes { get; set; }

    public int LowStockCount { get; set; }

    public int PendingDispatchCount { get; set; }

    public decimal InventoryValue { get; set; }

    public int TotalStockInToday { get; set; }

    public int TotalDispatchToday { get; set; }

    public List<DashboardMovementTrendPoint> MovementTrend { get; set; } = [];

    public List<Dispatch> PendingDispatches { get; set; } = [];

    public List<Item> LowStockItems { get; set; } = [];

    public List<Item> RecentItems { get; set; } = [];

    public List<StockMovement> RecentMovements { get; set; } = [];

    public List<StockMovement> RecentStockInTransactions { get; set; } = [];

    public List<StockMovement> RecentDispatchTransactions { get; set; } = [];

    public List<InventorySummaryItem> InventorySummary { get; set; } = [];

    public List<LocationInventorySummaryItem> InventoryByLocation { get; set; } = [];
}

public class InventorySummaryItem
{
    public string Category { get; set; } = string.Empty;

    public int ItemTypes { get; set; }

    public int Quantity { get; set; }

    public decimal Value { get; set; }
}

public class LocationInventorySummaryItem
{
    public string Location { get; set; } = string.Empty;

    public int ItemTypes { get; set; }

    public int Quantity { get; set; }
}

public class DashboardMovementTrendPoint
{
    public string Label { get; set; } = string.Empty;

    public int StockIn { get; set; }

    public int DispatchOut { get; set; }
}
