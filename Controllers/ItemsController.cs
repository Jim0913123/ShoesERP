using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class ItemsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ItemsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ViewInventory)]
    public async Task<IActionResult> Index(string? search, bool lowStockOnly = false, int pageNumber = 1)
    {
        var query = _context.Items
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(item =>
                item.Name.Contains(search) ||
                item.SKU.Contains(search) ||
                item.Barcode.Contains(search) ||
                item.Brand.Contains(search) ||
                item.Category.Contains(search));
        }

        if (lowStockOnly)
        {
            query = query.Where(item => item.Quantity <= item.ReorderLevel);
        }

        ViewData["Search"] = search;
        ViewData["LowStockOnly"] = lowStockOnly;

        var items = await PaginatedList<Item>.CreateAsync(query
            .OrderBy(item => item.Brand)
            .ThenBy(item => item.Name), pageNumber, 5);

        return View(items);
    }

    [Authorize(Policy = AppPolicies.ViewInventory)]
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var item = await _context.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        return item is null ? NotFound() : View(item);
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    public IActionResult Create()
    {
        return View(new Item());
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Item item)
    {
        if (await SkuExists(item.SKU))
        {
            ModelState.AddModelError(nameof(Item.SKU), "SKU must be unique.");
        }

        if (!string.IsNullOrWhiteSpace(item.Barcode) && await BarcodeExists(item.Barcode))
        {
            ModelState.AddModelError(nameof(Item.Barcode), "Barcode must be unique.");
        }

        if (!ModelState.IsValid)
        {
            return View(item);
        }

        item.Barcode = string.IsNullOrWhiteSpace(item.Barcode) ? $"BC-ITEM-{DateTime.UtcNow:MMddHHmmss}" : item.Barcode.Trim();
        item.CreatedAt = DateTime.UtcNow;
        item.Quantity = 0;
        _context.Add(item);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var item = await _context.Items.FindAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Item item)
    {
        if (id != item.Id)
        {
            return NotFound();
        }

        if (await SkuExists(item.SKU, item.Id))
        {
            ModelState.AddModelError(nameof(Item.SKU), "SKU must be unique.");
        }

        if (!string.IsNullOrWhiteSpace(item.Barcode) && await BarcodeExists(item.Barcode, item.Id))
        {
            ModelState.AddModelError(nameof(Item.Barcode), "Barcode must be unique.");
        }

        if (!ModelState.IsValid)
        {
            return View(item);
        }

        try
        {
            var existing = await _context.Items.FindAsync(id);
            if (existing is null)
            {
                return NotFound();
            }

            existing.Name = item.Name;
            existing.SKU = item.SKU;
            existing.Barcode = item.Barcode;
            existing.Brand = item.Brand;
            existing.Category = item.Category;
            existing.Size = item.Size;
            existing.Color = item.Color;
            existing.Price = item.Price;
            existing.ReorderLevel = item.ReorderLevel;
            existing.Status = item.Status;

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await ItemExists(item.Id))
            {
                return NotFound();
            }

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var item = await _context.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        return item is null ? NotFound() : View(item);
    }

    [Authorize(Policy = AppPolicies.ManageInventory)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.Items.FindAsync(id);

        if (item is not null)
        {
            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private Task<bool> ItemExists(int id)
    {
        return _context.Items.AnyAsync(item => item.Id == id);
    }

    private Task<bool> SkuExists(string sku, int? excludedItemId = null)
    {
        return _context.Items.AnyAsync(item =>
            item.SKU == sku && (!excludedItemId.HasValue || item.Id != excludedItemId.Value));
    }

    private Task<bool> BarcodeExists(string barcode, int? excludedItemId = null)
    {
        return _context.Items.AnyAsync(item =>
            item.Barcode == barcode && (!excludedItemId.HasValue || item.Id != excludedItemId.Value));
    }

}
