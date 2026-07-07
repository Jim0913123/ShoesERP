using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class StockController : Controller
{
    private readonly ApplicationDbContext _context;

    public StockController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ViewAuditLog)]
    public async Task<IActionResult> Index(string? search, string? quickFilter, DateTime? dateFrom, DateTime? dateTo, int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Movement Date");
        ViewData["DateFilter"] = dateFilter;

        var movements = dateFilter.Apply(_context.StockMovements
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.Supplier)
            .Include(x => x.StockLocation)
            .Include(x => x.PreviousStockLocation)
            .Include(x => x.ExpectedStockLocation)
            .Where(x => x.Type == "Stock In")
            .AsQueryable(), movement => movement.MovementDate);

        if (!string.IsNullOrWhiteSpace(search))
        {
            movements = movements.Where(movement =>
                movement.Type.Contains(search) ||
                movement.Reference.Contains(search) ||
                movement.Remarks.Contains(search) ||
                (movement.SourceType != null && movement.SourceType.Contains(search)) ||
                (movement.Item != null && movement.Item.Name.Contains(search)) ||
                (movement.Item != null && movement.Item.SKU.Contains(search)) ||
                (movement.Supplier != null && movement.Supplier.Name.Contains(search)) ||
                (movement.StockLocation != null && (
                    movement.StockLocation.Zone.Contains(search) ||
                    movement.StockLocation.Warehouse.Contains(search))) ||
                (movement.PreviousStockLocation != null && (
                    movement.PreviousStockLocation.Warehouse.Contains(search) ||
                    movement.PreviousStockLocation.Zone.Contains(search))) ||
                (movement.ExpectedStockLocation != null && (
                    movement.ExpectedStockLocation.Warehouse.Contains(search) ||
                    movement.ExpectedStockLocation.Zone.Contains(search))) ||
                (movement.ScanCode != null && movement.ScanCode.Contains(search)) ||
                (movement.MovedBy != null && movement.MovedBy.Contains(search)));
        }

        ViewData["Search"] = search;

        return View(await PaginatedList<StockMovement>.CreateAsync(movements.OrderByDescending(x => x.MovementDate), pageNumber, 5));
    }

    [Authorize(Policy = AppPolicies.ProcessStock)]
    public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new StockMovement());
    }

    [Authorize(Policy = AppPolicies.ProcessStock)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockMovement movement)
    {
        var item = await _context.Items.FindAsync(movement.ItemId);
        movement.Type = "Stock In";

        if (item is null)
        {
            ModelState.AddModelError(nameof(StockMovement.ItemId), "Please select an item.");
        }
        else if (movement.StockLocationId is not null)
        {
            movement.PreviousStockLocationId = item.CurrentStockLocationId;

            var locationHasCapacity = await HasLocationCapacityAsync(movement.StockLocationId.Value, movement.ItemId, movement.Quantity);
            if (!locationHasCapacity)
            {
                ModelState.AddModelError(nameof(StockMovement.StockLocationId), "Selected location is full.");
            }
        }

        if (movement.StockLocationId is null)
        {
            ModelState.AddModelError(nameof(StockMovement.StockLocationId), "Please select the warehouse location.");
        }

        if (string.IsNullOrWhiteSpace(movement.Reference))
        {
            ModelState.AddModelError(nameof(StockMovement.Reference), "Reference number is required.");
        }

        if (string.IsNullOrWhiteSpace(movement.SourceType))
        {
            ModelState.AddModelError(nameof(StockMovement.SourceType), "Please select the Stock In source.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists();
            return View(movement);
        }

        var now = DateTime.UtcNow;
        var movedBy = User.Identity?.Name ?? "System";
        var previousLocationId = item!.CurrentStockLocationId;
        var oldQuantity = item.Quantity;

        item.Quantity += movement.Quantity;
        item.CurrentStockLocationId = movement.StockLocationId;

        item.LastMovementAt = now;
        item.LastMovedBy = movedBy;

        movement.PreviousStockLocationId = movement.PreviousStockLocationId ?? previousLocationId;
        movement.IsMisplaced = movement.ExpectedStockLocationId.HasValue &&
            movement.StockLocationId.HasValue &&
            movement.ExpectedStockLocationId.Value != movement.StockLocationId.Value;
        movement.MovedBy = movedBy;
        movement.DestinationRecipient = null;
        movement.ScanCode = string.IsNullOrWhiteSpace(movement.ScanCode) ? item.Barcode : movement.ScanCode.Trim();
        movement.MovementDate = now;
        _context.StockMovements.Add(movement);
        await AddLocationStockAsync(item.Id, movement.StockLocationId!.Value, movement.Quantity, now);
        await _context.SaveChangesAsync();
        if (movement.IsMisplaced)
        {
            TempData["Warning"] = "Item was scanned into a location different from the expected location.";
        }

        TempData["Success"] = $"{item.Name} stock updated: {oldQuantity} + {movement.Quantity} = {item.Quantity}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists()
    {
        ViewBag.Items = new SelectList(await _context.Items.OrderBy(x => x.Name).ToListAsync(), "Id", "Name");
        ViewBag.Suppliers = new SelectList(await _context.Suppliers.OrderBy(x => x.Name).ToListAsync(), "Id", "Name");
        ViewBag.StockInSources = new SelectList(new[] { "Supplier Delivery", "Purchase Order", "Returned Item", "Initial Inventory Setup" });
        ViewBag.StockLocations = new SelectList(
            await _context.StockLocations
                .Where(x => x.Status == "Active" && x.Warehouse != "Returns")
                .OrderBy(x => x.Warehouse)
                .ThenBy(x => x.Zone)
                .ToListAsync(),
            "Id",
            "FullName");
    }

    private async Task<bool> HasLocationCapacityAsync(int locationId, int itemId, int incomingQuantity)
    {
        var location = await _context.StockLocations.FindAsync(locationId);
        if (location is null || location.Status == "Full")
        {
            return false;
        }

        var currentQuantity = await _context.ItemStockLocations
            .Where(stock => stock.StockLocationId == locationId)
            .SumAsync(stock => stock.Quantity);

        return currentQuantity + incomingQuantity <= location.Capacity;
    }

    private async Task AddLocationStockAsync(int itemId, int locationId, int quantity, DateTime updatedAt)
    {
        var balance = await _context.ItemStockLocations
            .FirstOrDefaultAsync(stock => stock.ItemId == itemId && stock.StockLocationId == locationId);

        if (balance is null)
        {
            _context.ItemStockLocations.Add(new ItemStockLocation
            {
                ItemId = itemId,
                StockLocationId = locationId,
                Quantity = quantity,
                UpdatedAt = updatedAt
            });
            return;
        }

        balance.Quantity += quantity;
        balance.UpdatedAt = updatedAt;
    }
}
