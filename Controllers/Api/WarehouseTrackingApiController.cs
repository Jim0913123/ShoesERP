using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers.Api;

[ApiController]
[Route("api/warehouse-tracking")]
[Authorize(Policy = AppPolicies.ViewStock)]
public class WarehouseTrackingApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public WarehouseTrackingApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<WarehouseTrackingSummaryResponse>> GetSummary()
    {
        await EnsureItemStockLocationsAsync();

        var totalItems = await _context.Items.AsNoTracking().CountAsync();
        var totalQuantity = await _context.ItemStockLocations.AsNoTracking().AnyAsync()
            ? await _context.ItemStockLocations.AsNoTracking().SumAsync(stock => stock.Quantity)
            : await _context.Items.AsNoTracking().SumAsync(item => item.Quantity);
        var totalLocations = await _context.StockLocations.AsNoTracking().CountAsync();
        var activeLocations = await _context.StockLocations.AsNoTracking().CountAsync(location => location.Status == "Active");
        var misplacedMovements = await _context.StockMovements.AsNoTracking().CountAsync(movement => movement.IsMisplaced);

        return new WarehouseTrackingSummaryResponse(
            totalItems,
            totalQuantity,
            totalLocations,
            activeLocations,
            misplacedMovements);
    }

    [HttpGet("items")]
    public async Task<ActionResult<IEnumerable<WarehouseTrackingItemResponse>>> GetItems([FromQuery] string? search, [FromQuery] int take = 50)
    {
        await EnsureItemStockLocationsAsync();

        take = Math.Clamp(take, 1, 200);

        var query = _context.Items
            .AsNoTracking()
            .Include(item => item.CurrentStockLocation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(item =>
                item.Name.Contains(search) ||
                item.SKU.Contains(search) ||
                item.Barcode.Contains(search));
        }

        var items = await query
            .OrderBy(item => item.Name)
            .ThenBy(item => item.SKU)
            .Take(take)
            .Select(item => new WarehouseTrackingItemResponse(
                item.Id,
                item.Name,
                item.SKU,
                item.Barcode,
                item.Quantity,
                item.CurrentStockLocationId,
                item.CurrentStockLocation == null ? null : item.CurrentStockLocation.FullName,
                item.LastMovementAt,
                item.LastMovedBy,
                Array.Empty<WarehouseTrackingItemLocationStockResponse>()))
            .ToListAsync();

        return await AttachLocationStocksAsync(items);
    }

    [HttpGet("items/{id:int}")]
    public async Task<ActionResult<WarehouseTrackingItemResponse>> GetItem(int id)
    {
        await EnsureItemStockLocationsAsync();

        var item = await _context.Items
            .AsNoTracking()
            .Include(item => item.CurrentStockLocation)
            .Where(item => item.Id == id)
            .Select(item => new WarehouseTrackingItemResponse(
                item.Id,
                item.Name,
                item.SKU,
                item.Barcode,
                item.Quantity,
                item.CurrentStockLocationId,
                item.CurrentStockLocation == null ? null : item.CurrentStockLocation.FullName,
                item.LastMovementAt,
                item.LastMovedBy,
                Array.Empty<WarehouseTrackingItemLocationStockResponse>()))
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound();
        }

        var items = await AttachLocationStocksAsync([item]);
        return items[0];
    }

    [HttpGet("locations")]
    public async Task<ActionResult<IEnumerable<WarehouseTrackingLocationResponse>>> GetLocations()
    {
        await EnsureItemStockLocationsAsync();

        var usedByLocation = await _context.ItemStockLocations
            .AsNoTracking()
            .GroupBy(stock => stock.StockLocationId)
            .Select(group => new { LocationId = group.Key, UsedQuantity = group.Sum(stock => stock.Quantity) })
            .ToDictionaryAsync(group => group.LocationId, group => group.UsedQuantity);

        var locations = await _context.StockLocations
            .AsNoTracking()
            .OrderBy(location => location.Warehouse)
            .ThenBy(location => location.Zone)
            .ToListAsync();

        return locations
            .Select(location =>
            {
                var usedQuantity = usedByLocation.TryGetValue(location.Id, out var used) ? used : 0;
                var availableQuantity = Math.Max(0, location.Capacity - usedQuantity);
                var utilizationPercent = location.Capacity == 0
                    ? 0
                    : Math.Round(usedQuantity * 100m / location.Capacity, 1);

                return new WarehouseTrackingLocationResponse(
                    location.Id,
                    location.FullName,
                    location.Warehouse,
                    location.Zone,
                    location.Capacity,
                    usedQuantity,
                    availableQuantity,
                    utilizationPercent,
                    location.Status);
            })
            .ToList();
    }

    [HttpGet("items/{id:int}/locations")]
    public async Task<ActionResult<IEnumerable<WarehouseTrackingItemLocationStockResponse>>> GetItemLocations(int id)
    {
        await EnsureItemStockLocationsAsync();

        var itemExists = await _context.Items.AsNoTracking().AnyAsync(item => item.Id == id);
        if (!itemExists)
        {
            return NotFound();
        }

        return await _context.ItemStockLocations
            .AsNoTracking()
            .Include(stock => stock.StockLocation)
            .Where(stock => stock.ItemId == id && stock.Quantity > 0)
            .OrderBy(stock => stock.StockLocation!.Warehouse)
            .ThenBy(stock => stock.StockLocation!.Zone)
            .Select(stock => new WarehouseTrackingItemLocationStockResponse(
                stock.StockLocationId,
                stock.StockLocation == null ? "Unknown location" : stock.StockLocation.FullName,
                stock.StockLocation == null ? string.Empty : stock.StockLocation.Warehouse,
                stock.StockLocation == null ? string.Empty : stock.StockLocation.Zone,
                stock.Quantity))
            .ToListAsync();
    }

    [HttpGet("movements")]
    public async Task<ActionResult<IEnumerable<WarehouseTrackingMovementResponse>>> GetMovements([FromQuery] bool misplacedOnly = false, [FromQuery] int take = 50)
    {
        take = Math.Clamp(take, 1, 200);

        var query = _context.StockMovements
            .AsNoTracking()
            .Include(movement => movement.Item)
            .Include(movement => movement.StockLocation)
            .Include(movement => movement.PreviousStockLocation)
            .Include(movement => movement.ExpectedStockLocation)
            .AsQueryable();

        if (misplacedOnly)
        {
            query = query.Where(movement => movement.IsMisplaced);
        }

        var movements = await query
            .OrderByDescending(movement => movement.MovementDate)
            .Take(take)
            .Select(movement => new WarehouseTrackingMovementResponse(
                movement.Id,
                movement.ItemId,
                movement.Item == null ? null : movement.Item.Name,
                movement.Type,
                movement.Quantity,
                movement.StockLocationId,
                movement.StockLocation == null ? null : movement.StockLocation.FullName,
                movement.PreviousStockLocationId,
                movement.PreviousStockLocation == null ? null : movement.PreviousStockLocation.FullName,
                movement.ExpectedStockLocationId,
                movement.ExpectedStockLocation == null ? null : movement.ExpectedStockLocation.FullName,
                movement.ScanCode,
                movement.MovedBy,
                movement.IsMisplaced,
                movement.MovementDate))
            .ToListAsync();

        return movements;
    }

    private async Task<List<WarehouseTrackingItemResponse>> AttachLocationStocksAsync(List<WarehouseTrackingItemResponse> items)
    {
        var itemIds = items.Select(item => item.Id).ToList();
        var stocks = await _context.ItemStockLocations
            .AsNoTracking()
            .Include(stock => stock.StockLocation)
            .Where(stock => itemIds.Contains(stock.ItemId) && stock.Quantity > 0)
            .OrderBy(stock => stock.StockLocation!.Warehouse)
            .ThenBy(stock => stock.StockLocation!.Zone)
            .Select(stock => new
            {
                stock.ItemId,
                LocationStock = new WarehouseTrackingItemLocationStockResponse(
                    stock.StockLocationId,
                    stock.StockLocation == null ? "Unknown location" : stock.StockLocation.FullName,
                    stock.StockLocation == null ? string.Empty : stock.StockLocation.Warehouse,
                    stock.StockLocation == null ? string.Empty : stock.StockLocation.Zone,
                    stock.Quantity)
            })
            .ToListAsync();

        var stocksByItem = stocks
            .GroupBy(stock => stock.ItemId)
            .ToDictionary(group => group.Key, group => group.Select(stock => stock.LocationStock).ToArray());

        return items
            .Select(item => item with
            {
                LocationStocks = stocksByItem.TryGetValue(item.Id, out var locationStocks)
                    ? locationStocks
                    : []
            })
            .ToList();
    }

    private async Task EnsureItemStockLocationsAsync()
    {
        var locations = await _context.StockLocations
            .OrderBy(location => location.Id)
            .ToListAsync();

        if (locations.Count == 0)
        {
            return;
        }

        var items = await _context.Items
            .Where(item => item.Quantity > 0)
            .OrderBy(item => item.Id)
            .ToListAsync();

        var existingItemIds = await _context.ItemStockLocations
            .Select(stock => stock.ItemId)
            .Distinct()
            .ToListAsync();
        var existingItemIdSet = existingItemIds.ToHashSet();

        var latestLocations = await _context.StockMovements
            .AsNoTracking()
            .Where(movement => movement.StockLocationId != null)
            .GroupBy(movement => movement.ItemId)
            .Select(group => new
            {
                ItemId = group.Key,
                StockLocationId = group
                    .OrderByDescending(movement => movement.MovementDate)
                    .Select(movement => movement.StockLocationId!.Value)
                    .First()
            })
            .ToDictionaryAsync(row => row.ItemId, row => row.StockLocationId);

        var now = DateTime.UtcNow;
        var addedAny = false;
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (existingItemIdSet.Contains(item.Id))
            {
                continue;
            }

            var locationId = item.CurrentStockLocationId
                ?? (latestLocations.TryGetValue(item.Id, out var latestLocationId) ? latestLocationId : locations[index % locations.Count].Id);
            item.CurrentStockLocationId ??= locationId;
            item.LastMovementAt ??= now;
            item.LastMovedBy ??= "System";

            _context.ItemStockLocations.Add(new ItemStockLocation
            {
                ItemId = item.Id,
                StockLocationId = locationId,
                Quantity = item.Quantity,
                UpdatedAt = now
            });
            addedAny = true;
        }

        if (addedAny)
        {
            await _context.SaveChangesAsync();
        }
    }
}

public record WarehouseTrackingSummaryResponse(
    int TotalItems,
    int TotalQuantity,
    int TotalLocations,
    int ActiveLocations,
    int MisplacedMovements);

public record WarehouseTrackingItemResponse(
    int Id,
    string Name,
    string SKU,
    string Barcode,
    int Quantity,
    int? CurrentStockLocationId,
    string? CurrentStockLocation,
    DateTime? LastMovementAt,
    string? LastMovedBy,
    IReadOnlyList<WarehouseTrackingItemLocationStockResponse> LocationStocks);

public record WarehouseTrackingItemLocationStockResponse(
    int StockLocationId,
    string LocationName,
    string Warehouse,
    string Place,
    int Quantity);

public record WarehouseTrackingLocationResponse(
    int Id,
    string FullName,
    string Warehouse,
    string Place,
    int Capacity,
    int UsedQuantity,
    int AvailableQuantity,
    decimal UtilizationPercent,
    string Status);

public record WarehouseTrackingMovementResponse(
    int Id,
    int ItemId,
    string? ItemName,
    string Type,
    int Quantity,
    int? StockLocationId,
    string? StockLocation,
    int? PreviousStockLocationId,
    string? PreviousStockLocation,
    int? ExpectedStockLocationId,
    string? ExpectedStockLocation,
    string? ScanCode,
    string? MovedBy,
    bool IsMisplaced,
    DateTime MovementDate);
