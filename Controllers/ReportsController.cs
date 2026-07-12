using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;
using RedondoMvcapp.Services;

namespace RedondoMvcapp.Controllers;

public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ReportsExcelExportService _excelExportService;

    public ReportsController(ApplicationDbContext context, ReportsExcelExportService excelExportService)
    {
        _context = context;
        _excelExportService = excelExportService;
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

        var lowStockQuery = BuildLowStockQuery(lowStockSearch);

        ViewBag.LowStock = await PaginatedList<Item>.CreateAsync(
            lowStockQuery.OrderBy(x => x.Quantity),
            lowStockPageNumber,
            5);

        ViewBag.Suppliers = await _context.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

        var movementsQuery = BuildMovementsQuery(dateFilter, movementSearch);

        ViewBag.Movements = await PaginatedList<StockMovement>.CreateAsync(
            movementsQuery.OrderByDescending(x => x.MovementDate),
            pageNumber,
            5);
        ViewBag.Dispatches = await dateFilter.Apply(_context.Dispatches.AsNoTracking().Include(x => x.Item).Include(x => x.StockLocation), dispatch => dispatch.DispatchDate).OrderByDescending(x => x.DispatchDate).Take(10).ToListAsync();
        ViewData["LowStockSearch"] = lowStockSearch;
        ViewData["MovementSearch"] = movementSearch;
        return View();
    }

    [Authorize(Policy = AppPolicies.ViewReports)]
    public async Task<IActionResult> ExportExcel(
        string? lowStockSearch,
        string? movementSearch,
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        CancellationToken cancellationToken)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Report Date");
        var items = await _context.Items.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);
        var suppliers = await _context.Suppliers.AsNoTracking().OrderBy(supplier => supplier.Name).ToListAsync(cancellationToken);
        var lowStockItems = BuildLowStockQuery(lowStockSearch)
            .OrderBy(item => item.Quantity)
            .AsAsyncEnumerable();
        var movements = BuildMovementsQuery(dateFilter, movementSearch)
            .OrderByDescending(movement => movement.MovementDate)
            .AsAsyncEnumerable();
        var dispatches = dateFilter.Apply(_context.Dispatches
                .AsNoTracking()
                .Include(dispatch => dispatch.Item)
                .Include(dispatch => dispatch.StockLocation)
                .AsQueryable(), dispatch => dispatch.DispatchDate)
            .OrderByDescending(dispatch => dispatch.DispatchDate)
            .AsAsyncEnumerable();

        var workbook = await _excelExportService.BuildWorkbookAsync(
            items,
            lowStockItems,
            suppliers,
            movements,
            dispatches,
            cancellationToken);
        var fileName = $"reports_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx";

        return File(
            workbook,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private IQueryable<Item> BuildLowStockQuery(string? lowStockSearch)
    {
        var query = _context.Items
            .AsNoTracking()
            .Where(item => item.Quantity <= item.ReorderLevel);

        if (!string.IsNullOrWhiteSpace(lowStockSearch))
        {
            query = query.Where(item =>
                item.Name.Contains(lowStockSearch) ||
                item.SKU.Contains(lowStockSearch) ||
                item.Brand.Contains(lowStockSearch) ||
                item.Category.Contains(lowStockSearch));
        }

        return query;
    }

    private IQueryable<StockMovement> BuildMovementsQuery(DateFilterViewModel dateFilter, string? movementSearch)
    {
        var query = dateFilter.Apply(_context.StockMovements
            .AsNoTracking()
            .Include(movement => movement.Item)
            .Include(movement => movement.StockLocation)
            .AsQueryable(), movement => movement.MovementDate);

        if (!string.IsNullOrWhiteSpace(movementSearch))
        {
            query = query.Where(movement =>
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

        return query;
    }
}
