using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class WarehouseTrackingController : Controller
{
    private readonly ApplicationDbContext _context;

    public WarehouseTrackingController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ViewStock)]
    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        await EnsureItemStockLocationsAsync();

        var itemQuery = _context.Items
            .AsNoTracking()
            .Include(item => item.CurrentStockLocation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            itemQuery = itemQuery.Where(item =>
                item.Name.Contains(search) ||
                item.SKU.Contains(search) ||
                item.Barcode.Contains(search));
        }

        var locations = await _context.StockLocations
            .AsNoTracking()
            .OrderBy(location => location.Warehouse)
            .ThenBy(location => location.Zone)
            .ToListAsync();

        var usedByLocation = await _context.ItemStockLocations
            .AsNoTracking()
            .GroupBy(stock => stock.StockLocationId)
            .Select(group => new { LocationId = group.Key, UsedQuantity = group.Sum(stock => stock.Quantity) })
            .ToDictionaryAsync(group => group.LocationId, group => group.UsedQuantity);

        var itemLocationStocks = await _context.ItemStockLocations
            .AsNoTracking()
            .Include(stock => stock.StockLocation)
            .Where(stock => stock.Quantity > 0)
            .OrderBy(stock => stock.StockLocation!.Warehouse)
            .ThenBy(stock => stock.StockLocation!.Zone)
            .Select(stock => new ItemLocationStockSummary
            {
                ItemId = stock.ItemId,
                StockLocationId = stock.StockLocationId,
                LocationName = stock.StockLocation == null ? "Unknown location" : stock.StockLocation.FullName,
                Quantity = stock.Quantity
            })
            .ToListAsync();

        var model = new WarehouseTrackingViewModel
        {
            Search = search,
            Items = await PaginatedList<Item>.CreateAsync(itemQuery
                .OrderBy(item => item.Name)
                .ThenBy(item => item.SKU), pageNumber, 5),
            Locations = locations
                .Select(location => new StockLocationUtilization
                {
                    Location = location,
                    UsedQuantity = usedByLocation.TryGetValue(location.Id, out var usedQuantity) ? usedQuantity : 0
                })
                .ToList(),
            Movements = await _context.StockMovements
                .AsNoTracking()
                .Include(movement => movement.Item)
                .Include(movement => movement.StockLocation)
                .Include(movement => movement.PreviousStockLocation)
                .OrderByDescending(movement => movement.MovementDate)
                .Take(20)
                .ToListAsync(),
            MisplacedMovements = await _context.StockMovements
                .AsNoTracking()
                .Include(movement => movement.Item)
                .Include(movement => movement.StockLocation)
                .Include(movement => movement.ExpectedStockLocation)
                .Where(movement => movement.IsMisplaced)
                .OrderByDescending(movement => movement.MovementDate)
                .Take(10)
                .ToListAsync(),
            ItemLocationStocks = itemLocationStocks
                .GroupBy(stock => stock.ItemId)
                .ToDictionary(group => group.Key, group => group.ToList())
        };

        return View(model);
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
