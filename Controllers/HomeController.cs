using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? quickFilter, DateTime? dateFrom, DateTime? dateTo)
    {
        if (User.IsInRole(AppRoles.Auditor))
        {
            return RedirectToAction("Index", "Reports");
        }

        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Dashboard Date");
        ViewData["DateFilter"] = dateFilter;

        var items = await _context.Items
            .AsNoTracking()
            .Include(item => item.CurrentStockLocation)
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync();

        var filteredMovements = dateFilter.Apply(_context.StockMovements.AsNoTracking(), movement => movement.MovementDate);
        var filteredDispatches = dateFilter.Apply(_context.Dispatches.AsNoTracking(), dispatch => dispatch.DispatchDate);

        var recentMovements = await filteredMovements
            .AsNoTracking()
            .Include(movement => movement.Item)
            .Include(movement => movement.StockLocation)
            .OrderByDescending(movement => movement.MovementDate)
            .Take(5)
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var recentStockInTransactions = await filteredMovements
            .AsNoTracking()
            .Include(movement => movement.Item)
            .Include(movement => movement.StockLocation)
            .Where(movement => movement.Type == "Stock In")
            .OrderByDescending(movement => movement.MovementDate)
            .Take(5)
            .ToListAsync();

        var recentDispatchTransactions = await filteredMovements
            .AsNoTracking()
            .Include(movement => movement.Item)
            .Include(movement => movement.StockLocation)
            .Where(movement => movement.Type == "Dispatch")
            .OrderByDescending(movement => movement.MovementDate)
            .Take(5)
            .ToListAsync();

        var openDispatchesQuery = _context.Dispatches
            .AsNoTracking()
            .Include(dispatch => dispatch.Item)
            .Include(dispatch => dispatch.StockLocation)
            .Where(dispatch =>
                dispatch.DeliveryStatus != Dispatch.DeliveredStatus &&
                dispatch.DeliveryStatus != Dispatch.CancelledStatus &&
                dispatch.DeliveryStatus != Dispatch.RejectedStatus);

        var pendingDispatchCount = await openDispatchesQuery.CountAsync();
        var pendingDispatches = await openDispatchesQuery
            .OrderBy(dispatch => dispatch.DeliverySchedule ?? dispatch.EstimatedDeliveryDate ?? dispatch.DispatchDate)
            .Take(6)
            .ToListAsync();
        var trendStart = dateFilter.StartDate ?? today.AddDays(-6);
        var trendEndExclusive = dateFilter.EndDateExclusive ?? tomorrow;
        if ((trendEndExclusive - trendStart).TotalDays > 31)
        {
            trendStart = trendEndExclusive.AddDays(-31);
        }

        var trendDays = Math.Max(1, (int)(trendEndExclusive - trendStart).TotalDays);
        var movementTrendRows = await filteredMovements
            .GroupBy(movement => new { Date = movement.MovementDate.Date, movement.Type })
            .Select(group => new
            {
                group.Key.Date,
                group.Key.Type,
                Quantity = group.Sum(movement => movement.Quantity)
            })
            .ToListAsync();
        var movementTrend = Enumerable.Range(0, trendDays)
            .Select(offset =>
            {
                var date = trendStart.AddDays(offset);
                return new DashboardMovementTrendPoint
                {
                    Label = date.ToString("MMM dd"),
                    StockIn = movementTrendRows
                        .Where(row => row.Date == date && row.Type == "Stock In")
                        .Sum(row => row.Quantity),
                    DispatchOut = movementTrendRows
                        .Where(row => row.Date == date && row.Type == "Dispatch")
                        .Sum(row => row.Quantity)
                };
            })
            .ToList();

        var locationStock = await _context.ItemStockLocations
            .AsNoTracking()
            .Include(stock => stock.StockLocation)
            .GroupBy(stock => new
            {
                Warehouse = stock.StockLocation == null ? null : stock.StockLocation.Warehouse,
                Zone = stock.StockLocation == null ? null : stock.StockLocation.Zone
            })
            .Select(group => new LocationInventorySummaryItem
            {
                Location = group.Key.Warehouse == null
                    ? "Unassigned"
                    : group.Key.Zone == null || group.Key.Zone == string.Empty
                        ? group.Key.Warehouse
                        : group.Key.Warehouse + " / " + group.Key.Zone,
                ItemTypes = group.Select(stock => stock.ItemId).Distinct().Count(),
                Quantity = group.Sum(stock => stock.Quantity)
            })
            .OrderByDescending(summary => summary.Quantity)
            .ToListAsync();

        var dashboard = new DashboardViewModel
        {
            TotalItemTypes = items.Count,
            TotalShoes = items.Sum(item => item.Quantity),
            LowStockCount = items.Count(item => item.Quantity <= item.ReorderLevel),
            PendingDispatchCount = pendingDispatchCount,
            InventoryValue = items.Sum(item => item.Price * item.Quantity),
            TotalStockInToday = await filteredMovements
                .Where(movement => movement.Type == "Stock In")
                .SumAsync(movement => movement.Quantity),
            TotalDispatchToday = await filteredMovements
                .Where(movement => movement.Type == "Dispatch")
                .SumAsync(movement => movement.Quantity),
            MovementTrend = movementTrend,
            PendingDispatches = pendingDispatches,
            LowStockItems = items
                .Where(item => item.Quantity <= item.ReorderLevel)
                .OrderBy(item => item.Quantity)
                .Take(10)
                .ToList(),
            RecentItems = items.Take(5).ToList(),
            RecentMovements = recentMovements,
            RecentStockInTransactions = recentStockInTransactions,
            RecentDispatchTransactions = recentDispatchTransactions,
            InventorySummary = items
                .GroupBy(item => item.Category)
                .Select(group => new InventorySummaryItem
                {
                    Category = group.Key,
                    ItemTypes = group.Count(),
                    Quantity = group.Sum(item => item.Quantity),
                    Value = group.Sum(item => item.Price * item.Quantity)
                })
                .OrderByDescending(summary => summary.Quantity)
                .ToList(),
            InventoryByLocation = locationStock.Count > 0
                ? locationStock
                : items
                    .GroupBy(item => item.CurrentStockLocation?.FullName ?? "Unassigned")
                    .Select(group => new LocationInventorySummaryItem
                    {
                        Location = group.Key,
                        ItemTypes = group.Count(),
                        Quantity = group.Sum(item => item.Quantity)
                    })
                    .OrderByDescending(summary => summary.Quantity)
                    .ToList()
        };

        return View(dashboard);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
