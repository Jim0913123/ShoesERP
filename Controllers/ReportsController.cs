using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ViewReports)]
    public async Task<IActionResult> Index(
        string? lowStockSearch,
        string? movementSearch,
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        int lowStockPageNumber = 1,
        int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Report Date");
        ViewData["DateFilter"] = dateFilter;
        ViewBag.Items = await _context.Items.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

        var lowStockQuery = _context.Items
            .AsNoTracking()
            .Where(x => x.Quantity <= x.ReorderLevel);

        if (!string.IsNullOrWhiteSpace(lowStockSearch))
        {
            lowStockQuery = lowStockQuery.Where(item =>
                item.Name.Contains(lowStockSearch) ||
                item.SKU.Contains(lowStockSearch) ||
                item.Brand.Contains(lowStockSearch) ||
                item.Category.Contains(lowStockSearch));
        }

        ViewBag.LowStock = await PaginatedList<Item>.CreateAsync(
            lowStockQuery.OrderBy(x => x.Quantity),
            lowStockPageNumber,
            5);

        ViewBag.Suppliers = await _context.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

        var movementsQuery = dateFilter.Apply(_context.StockMovements
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.StockLocation)
            .AsQueryable(), movement => movement.MovementDate);

        if (!string.IsNullOrWhiteSpace(movementSearch))
        {
            movementsQuery = movementsQuery.Where(movement =>
                movement.Type.Contains(movementSearch) ||
                movement.Reference.Contains(movementSearch) ||
                movement.Remarks.Contains(movementSearch) ||
                (movement.Item != null && movement.Item.Name.Contains(movementSearch)) ||
                (movement.Item != null && movement.Item.SKU.Contains(movementSearch)) ||
                (movement.StockLocation != null && (
                    movement.StockLocation.Warehouse.Contains(movementSearch) ||
                    movement.StockLocation.Zone.Contains(movementSearch) ||
                    movement.StockLocation.Status.Contains(movementSearch))));
        }

        ViewBag.Movements = await PaginatedList<StockMovement>.CreateAsync(
            movementsQuery.OrderByDescending(x => x.MovementDate),
            pageNumber,
            5);
        ViewBag.Dispatches = await dateFilter.Apply(_context.Dispatches.AsNoTracking().Include(x => x.Item).Include(x => x.StockLocation), dispatch => dispatch.DispatchDate).OrderByDescending(x => x.DispatchDate).Take(10).ToListAsync();
        ViewData["LowStockSearch"] = lowStockSearch;
        ViewData["MovementSearch"] = movementSearch;
        return View();
    }
}
