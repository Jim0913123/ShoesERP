using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;
using RedondoMvcapp.Services;

namespace RedondoMvcapp.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.WarehouseManager + "," + AppRoles.Auditor)]
public class AuditLogsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly AuditLogExcelExportService _excelExportService;

    public AuditLogsController(ApplicationDbContext context, AuditLogExcelExportService excelExportService)
    {
        _context = context;
        _excelExportService = excelExportService;
    }

    public async Task<IActionResult> Index(
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        string? user,
        string? actionType,
        string? module,
        string? warehouse,
        int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Activity Date");
        ViewData["DateFilter"] = dateFilter;
        var query = BuildFilteredQuery(dateFilter, user, actionType, module, warehouse);

        ViewData["DateFrom"] = dateFilter.DateFrom?.ToString("yyyy-MM-dd");
        ViewData["DateTo"] = dateFilter.DateTo?.ToString("yyyy-MM-dd");
        ViewData["User"] = user;
        ViewData["ActionType"] = actionType;
        ViewData["Module"] = module;
        ViewData["Warehouse"] = warehouse;
        ViewBag.ActionTypes = await _context.AuditLogs
            .AsNoTracking()
            .Select(log => log.ActionType)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();
        ViewBag.Modules = await _context.AuditLogs
            .AsNoTracking()
            .Select(log => log.Module)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();
        ViewBag.Warehouses = await _context.AuditLogs
            .AsNoTracking()
            .Where(log => log.Warehouse != null)
            .Select(log => log.Warehouse!)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();

        return View(await PaginatedList<AuditLog>.CreateAsync(
            query.OrderByDescending(log => log.Timestamp),
            pageNumber,
            5));
    }

    public async Task<IActionResult> ExportExcel(
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        string? user,
        string? actionType,
        string? module,
        string? warehouse,
        CancellationToken cancellationToken)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Activity Date");
        var filteredQuery = BuildFilteredQuery(dateFilter, user, actionType, module, warehouse);

        if (!await filteredQuery.AnyAsync(cancellationToken))
        {
            return NoContent();
        }

        var query = filteredQuery
            .OrderByDescending(log => log.Timestamp)
            .AsAsyncEnumerable();

        var workbook = await _excelExportService.BuildWorkbookAsync(query, cancellationToken);
        var fileName = $"audit_logs_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx";

        return File(
            workbook,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private IQueryable<AuditLog> BuildFilteredQuery(
        DateFilterViewModel dateFilter,
        string? user,
        string? actionType,
        string? module,
        string? warehouse)
    {
        var query = dateFilter.Apply(_context.AuditLogs.AsNoTracking().AsQueryable(), log => log.Timestamp);

        if (!string.IsNullOrWhiteSpace(user))
        {
            query = query.Where(log =>
                (log.UserName != null && log.UserName.Contains(user)) ||
                (log.UserId != null && log.UserId.Contains(user)));
        }

        if (!string.IsNullOrWhiteSpace(actionType))
        {
            query = query.Where(log => log.ActionType == actionType);
        }

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(log => log.Module == module);
        }

        if (!string.IsNullOrWhiteSpace(warehouse))
        {
            query = query.Where(log => log.Warehouse == warehouse);
        }

        return query;
    }
}
