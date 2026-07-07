namespace RedondoMvcapp.Models;

public class WarehouseTrackingViewModel
{
    public string? Search { get; set; }

    public PaginatedList<Item> Items { get; set; } = new([], 0, 1, 5);

    public List<StockLocationUtilization> Locations { get; set; } = [];

    public List<StockMovement> Movements { get; set; } = [];

    public List<StockMovement> MisplacedMovements { get; set; } = [];

    public Dictionary<int, List<ItemLocationStockSummary>> ItemLocationStocks { get; set; } = [];
}

public class StockLocationUtilization
{
    public StockLocation Location { get; set; } = new();

    public int UsedQuantity { get; set; }

    public int AvailableQuantity => Math.Max(0, Location.Capacity - UsedQuantity);

    public decimal UtilizationPercent => Location.Capacity == 0
        ? 0
        : Math.Round(UsedQuantity * 100m / Location.Capacity, 1);
}

public class ItemLocationStockSummary
{
    public int ItemId { get; set; }

    public int StockLocationId { get; set; }

    public string LocationName { get; set; } = string.Empty;

    public int Quantity { get; set; }
}
