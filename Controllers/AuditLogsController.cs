using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.WarehouseManager)]
public class AuditLogsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AuditLogsController(ApplicationDbContext context)
    {
        _context = context;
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
}
