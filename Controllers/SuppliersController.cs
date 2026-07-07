using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class SuppliersController : Controller
{
    private readonly ApplicationDbContext _context;

    public SuppliersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Index(string? search, int pageNumber = 1)
    {
        var suppliers = _context.Suppliers
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            suppliers = suppliers.Where(supplier =>
                supplier.Name.Contains(search) ||
                supplier.ContactPerson.Contains(search) ||
                supplier.Phone.Contains(search) ||
                supplier.Email.Contains(search) ||
                supplier.Address.Contains(search) ||
                supplier.SuppliedItems.Contains(search));
        }

        ViewData["Search"] = search;

        return View(await PaginatedList<Supplier>.CreateAsync(suppliers.OrderBy(x => x.Name), pageNumber, 5));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public IActionResult Create() => View(new Supplier());

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Details(int id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        return supplier is null ? NotFound() : View(supplier);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Supplier supplier)
    {
        if (!ModelState.IsValid) return View(supplier);
        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Edit(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        return supplier is null ? NotFound() : View(supplier);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Supplier supplier)
    {
        if (id != supplier.Id) return NotFound();
        if (!ModelState.IsValid) return View(supplier);
        _context.Update(supplier);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _context.Suppliers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return supplier is null ? NotFound() : View(supplier);
    }

    [Authorize(Policy = AppPolicies.ManageLocations)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier is not null)
        {
            _context.Suppliers.Remove(supplier);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}
