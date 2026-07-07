using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class LocationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public LocationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        var locations = _context.StockLocations
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            locations = locations.Where(location =>
                location.Zone.Contains(search) ||
                location.Warehouse.Contains(search) ||
                location.Status.Contains(search));
        }

        ViewData["Search"] = search;

        return View(await PaginatedList<StockLocation>.CreateAsync(locations
            .OrderBy(x => x.Warehouse)
            .ThenBy(x => x.Zone), pageNumber, 5));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public IActionResult Create() => View(new StockLocation());

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Details(int id)
    {
        var location = await _context.StockLocations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        return location is null ? NotFound() : View(location);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockLocation location)
    {
        NormalizeWarehousePlace(location);
        if (!ModelState.IsValid) return View(location);
        _context.StockLocations.Add(location);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Edit(int id)
    {
        var location = await _context.StockLocations.FindAsync(id);
        return location is null ? NotFound() : View(location);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StockLocation location)
    {
        if (id != location.Id) return NotFound();
        NormalizeWarehousePlace(location);
        if (!ModelState.IsValid) return View(location);
        _context.Update(location);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Delete(int id)
    {
        var location = await _context.StockLocations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return location is null ? NotFound() : View(location);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var location = await _context.StockLocations.FindAsync(id);
        if (location is not null)
        {
            _context.StockLocations.Remove(location);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private static void NormalizeWarehousePlace(StockLocation location)
    {
        location.Aisle = "N/A";
        location.Rack = "N/A";
        location.Shelf = "N/A";
        location.Bin = "N/A";
    }

}
