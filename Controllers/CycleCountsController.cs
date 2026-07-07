using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

[Authorize(Policy = AppPolicies.ManageCycleCounts)]
public class CycleCountsController : Controller
{
    private readonly ApplicationDbContext _context;

    public CycleCountsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? status,
        string? countType,
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        ViewData["DateFilter"] = dateFilter;
        var counts = ApplyRoleScope(_context.CycleCounts
            .AsNoTracking()
            .Include(count => count.StockLocation)
            .Include(count => count.Items));

        counts = dateFilter.Apply(ApplyFilters(counts, search, status, countType, null, null), count => count.CreatedAt);

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        ViewData["CountType"] = countType;
        ViewData["DateFrom"] = dateFilter.DateFrom?.ToString("yyyy-MM-dd");
        ViewData["DateTo"] = dateFilter.DateTo?.ToString("yyyy-MM-dd");
        ViewBag.CountTypes = CycleCount.CountTypes;
        ViewBag.Statuses = CycleCount.Statuses;
        var scopedCounts = dateFilter.Apply(ApplyRoleScope(_context.CycleCounts.AsNoTracking()), count => count.CreatedAt);
        ViewBag.TotalToday = await scopedCounts.CountAsync();
        ViewBag.PendingReview = await scopedCounts
            .CountAsync(count => count.Status == CycleCount.PendingReviewStatus);
        ViewBag.PostedThisMonth = await scopedCounts
            .CountAsync(count => count.Status == CycleCount.PostedStatus &&
                count.PostedAt != null);
        ViewBag.OpenCounts = await scopedCounts
            .CountAsync(count => count.Status == CycleCount.DraftStatus ||
                count.Status == CycleCount.InProgressStatus ||
                count.Status == CycleCount.PendingReviewStatus);

        return View(await PaginatedList<CycleCount>.CreateAsync(
            counts.OrderByDescending(count => count.CreatedAt),
            pageNumber,
            5));
    }

    public async Task<IActionResult> Create()
    {
        await EnsureItemStockLocationsAsync();
        await LoadListsAsync();
        return View(new CycleCount
        {
            CountNumber = GenerateCountNumber(),
            StartDate = DateTime.Today,
            DueDate = DateTime.Today.AddDays(1),
            Status = CycleCount.DraftStatus
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CycleCount count, string? skuList)
    {
        await EnsureItemStockLocationsAsync();

        if (!CycleCount.CountTypes.Contains(count.Type))
        {
            ModelState.AddModelError(nameof(CycleCount.Type), "Please select a valid cycle count type.");
        }

        if (count.DueDate.Date < count.StartDate.Date)
        {
            ModelState.AddModelError(nameof(CycleCount.DueDate), "Due date cannot be earlier than the start date.");
        }

        var stockQuery = _context.ItemStockLocations
            .AsNoTracking()
            .Include(stock => stock.Item)
            .Include(stock => stock.StockLocation)
            .Where(stock => stock.Quantity > 0 && stock.Item != null && stock.Item.Status == "Active")
            .AsQueryable();

        if (count.StockLocationId is not null)
        {
            var locationExists = await _context.StockLocations
                .AnyAsync(location =>
                    location.Id == count.StockLocationId &&
                    location.Status == "Active");
            if (!locationExists)
            {
                ModelState.AddModelError(nameof(CycleCount.StockLocationId), "Warehouse location must exist.");
            }

            stockQuery = stockQuery.Where(stock => stock.StockLocationId == count.StockLocationId);
        }

        if (!string.IsNullOrWhiteSpace(count.Warehouse))
        {
            stockQuery = stockQuery.Where(stock => stock.StockLocation != null &&
                stock.StockLocation.Warehouse == count.Warehouse);
        }

        if (!string.IsNullOrWhiteSpace(count.ProductCategory))
        {
            stockQuery = stockQuery.Where(stock => stock.Item != null && stock.Item.Category == count.ProductCategory);
        }

        var skuFilters = ParseSkuList(skuList);
        if (skuFilters.Count > 0)
        {
            stockQuery = stockQuery.Where(stock => stock.Item != null &&
                (skuFilters.Contains(stock.Item.SKU) || skuFilters.Contains(stock.Item.Barcode)));
        }

        var stocks = await stockQuery
            .OrderBy(stock => stock.Item!.SKU)
            .ThenBy(stock => stock.StockLocation!.Warehouse)
            .ThenBy(stock => stock.StockLocation!.Zone)
            .ToListAsync();

        if (stocks.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "No active inventory items matched the selected count scope.");
        }

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            ViewBag.SkuList = skuList;
            return View(count);
        }

        var now = DateTime.UtcNow;
        count.CountNumber = string.IsNullOrWhiteSpace(count.CountNumber)
            ? GenerateCountNumber()
            : count.CountNumber.Trim().ToUpperInvariant();
        count.Status = CycleCount.DraftStatus;
        count.CreatedBy = User.Identity?.Name ?? "System";
        count.CreatedAt = now;
        count.UpdatedAt = now;
        count.Items = stocks
            .Select(stock =>
            {
                return new CycleCountItem
                {
                    ItemId = stock.ItemId,
                    StockLocationId = stock.StockLocationId,
                    SystemQuantity = stock.Quantity,
                    Status = CycleCountItem.NotCountedStatus
                };
            })
            .ToList();

        if (count.Items.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "No stock balances matched the selected count scope.");
            await LoadListsAsync();
            ViewBag.SkuList = skuList;
            return View(count);
        }

        _context.CycleCounts.Add(count);
        await _context.SaveChangesAsync();
        await AddLogAsync(count.Id, "Created", null, $"Generated count sheet with {count.Items.Count} items.");
        await _context.SaveChangesAsync();

        TempData["Success"] = "Cycle count sheet generated. Start the count when the team is ready.";
        return RedirectToAction(nameof(Details), new { id = count.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var count = await _context.CycleCounts
            .AsNoTracking()
            .Include(cycleCount => cycleCount.StockLocation)
            .Include(cycleCount => cycleCount.Items)
                .ThenInclude(row => row.Item)
            .Include(cycleCount => cycleCount.Items)
                .ThenInclude(row => row.StockLocation)
            .FirstOrDefaultAsync(cycleCount => cycleCount.Id == id);

        if (count is null || !CanView(count))
        {
            return NotFound();
        }

        ViewBag.Logs = await _context.CycleCountLogs
            .AsNoTracking()
            .Where(log => log.CycleCountId == id)
            .OrderByDescending(log => log.Timestamp)
            .ToListAsync();
        ViewBag.CanApprove = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.WarehouseManager);

        return View(count);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        var count = await _context.CycleCounts.FindAsync(id);
        if (count is null || !CanView(count))
        {
            return NotFound();
        }

        if (count.Status != CycleCount.DraftStatus)
        {
            TempData["Error"] = "Only draft cycle counts can be started.";
            return RedirectToAction(nameof(Details), new { id });
        }

        count.Status = CycleCount.InProgressStatus;
        count.UpdatedAt = DateTime.UtcNow;
        await AddLogAsync(id, "Started", CycleCount.DraftStatus, CycleCount.InProgressStatus);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Cycle count is now in progress.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitCounts(int id, List<int> rowIds, List<int?> physicalQuantities, List<string?> remarks)
    {
        var count = await _context.CycleCounts
            .Include(cycleCount => cycleCount.Items)
                .ThenInclude(row => row.Item)
            .FirstOrDefaultAsync(cycleCount => cycleCount.Id == id);

        if (count is null || !CanView(count))
        {
            return NotFound();
        }

        if (count.Status != CycleCount.InProgressStatus && count.Status != CycleCount.DraftStatus)
        {
            TempData["Error"] = "Counts can only be entered while the sheet is Draft or In Progress.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (count.Status == CycleCount.DraftStatus)
        {
            count.Status = CycleCount.InProgressStatus;
        }

        var now = DateTime.UtcNow;
        var userName = User.Identity?.Name ?? "System";
        for (var index = 0; index < rowIds.Count; index++)
        {
            var row = count.Items.FirstOrDefault(item => item.Id == rowIds[index]);
            if (row is null)
            {
                continue;
            }

            var physicalQuantity = index < physicalQuantities.Count ? physicalQuantities[index] : null;
            if (physicalQuantity is null)
            {
                continue;
            }

            if (physicalQuantity.Value < 0)
            {
                TempData["Error"] = "Physical quantity cannot be negative.";
                return RedirectToAction(nameof(Details), new { id });
            }

            row.PhysicalQuantity = physicalQuantity;
            row.VarianceQuantity = physicalQuantity.Value - row.SystemQuantity;
            row.VarianceCategory = ClassifyVariance(row.SystemQuantity, row.VarianceQuantity);
            row.Status = CycleCountItem.CountedStatus;
            row.Remarks = index < remarks.Count ? remarks[index] : row.Remarks;
            row.CountedBy = userName;
            row.CountedAt = now;
        }

        if (count.Items.Any(item => item.PhysicalQuantity is null))
        {
            TempData["Error"] = "Please enter a physical count for every item before submitting for review.";
            return RedirectToAction(nameof(Details), new { id });
        }

        count.Status = CycleCount.PendingReviewStatus;
        count.UpdatedAt = now;
        await AddLogAsync(id, "Submitted", CycleCount.InProgressStatus, CycleCount.PendingReviewStatus);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Cycle count submitted for admin review.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveCycleCounts)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var count = await _context.CycleCounts.FindAsync(id);
        if (count is null || !CanView(count))
        {
            return NotFound();
        }

        if (count.Status != CycleCount.PendingReviewStatus)
        {
            TempData["Error"] = "Only pending review cycle counts can be approved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        count.Status = CycleCount.ApprovedStatus;
        count.ApprovedBy = User.Identity?.Name ?? "System";
        count.ApprovedAt = DateTime.UtcNow;
        count.UpdatedAt = DateTime.UtcNow;
        await AddLogAsync(id, "Approved", CycleCount.PendingReviewStatus, CycleCount.ApprovedStatus);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Cycle count approved. Post it to update inventory.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveCycleCounts)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var count = await _context.CycleCounts.FindAsync(id);
        if (count is null || !CanView(count))
        {
            return NotFound();
        }

        if (count.Status != CycleCount.PendingReviewStatus)
        {
            TempData["Error"] = "Only pending review cycle counts can be rejected.";
            return RedirectToAction(nameof(Details), new { id });
        }

        count.Status = CycleCount.RejectedStatus;
        count.ApprovedBy = User.Identity?.Name ?? "System";
        count.ApprovedAt = DateTime.UtcNow;
        count.UpdatedAt = DateTime.UtcNow;
        await AddLogAsync(id, "Rejected", CycleCount.PendingReviewStatus, rejectionReason ?? CycleCount.RejectedStatus);
        await _context.SaveChangesAsync();

        TempData["Error"] = "Cycle count rejected. Inventory was not updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveCycleCounts)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(int id)
    {
        var count = await _context.CycleCounts
            .Include(cycleCount => cycleCount.Items)
                .ThenInclude(row => row.Item)
            .FirstOrDefaultAsync(cycleCount => cycleCount.Id == id);

        if (count is null)
        {
            return NotFound();
        }

        if (count.Status != CycleCount.ApprovedStatus)
        {
            TempData["Error"] = "Only approved cycle counts can be posted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var now = DateTime.UtcNow;
        var userName = User.Identity?.Name ?? "System";
        var varianceRows = count.Items
            .Where(row => row.PhysicalQuantity is not null && row.VarianceQuantity != 0 && row.Item is not null)
            .ToList();

        await using var transaction = await _context.Database.BeginTransactionAsync();
        for (var index = 0; index < varianceRows.Count; index++)
        {
            var row = varianceRows[index];
            var item = row.Item!;
            var oldQuantity = item.Quantity;
            var oldLocationQuantity = row.SystemQuantity;
            var newQuantity = row.PhysicalQuantity!.Value;

            item.Quantity = Math.Max(0, item.Quantity + (newQuantity - oldLocationQuantity));
            item.CurrentStockLocationId = row.StockLocationId ?? item.CurrentStockLocationId;
            item.LastMovementAt = now;
            item.LastMovedBy = userName;
            if (row.StockLocationId is not null)
            {
                await SetLocationStockAsync(item.Id, row.StockLocationId.Value, newQuantity, now);
            }

            var adjustment = new InventoryAdjustment
            {
                AdjustmentNumber = GenerateAdjustmentNumber(count.CountNumber, index + 1),
                AdjustmentDate = now,
                ItemId = item.Id,
                StockLocationId = row.StockLocationId,
                Type = InventoryAdjustment.CycleCountAdjustmentType,
                SystemQuantity = oldLocationQuantity,
                PhysicalQuantity = newQuantity,
                AdjustmentQuantity = newQuantity - oldLocationQuantity,
                Reason = "Cycle Count Adjustment",
                Remarks = $"{count.CountNumber}: {row.VarianceCategory}. {row.Remarks}".Trim(),
                Status = InventoryAdjustment.ApprovedStatus,
                CreatedBy = "Cycle Count",
                ApprovedBy = userName,
                ApprovedAt = now,
                CreatedAt = now,
                UpdatedAt = now
            };
            _context.InventoryAdjustments.Add(adjustment);

            _context.StockMovements.Add(new StockMovement
            {
                ItemId = item.Id,
                StockLocationId = row.StockLocationId,
                Type = row.VarianceQuantity > 0 ? "Adjustment In" : "Adjustment Out",
                Quantity = Math.Abs(row.VarianceQuantity),
                Reference = count.CountNumber,
                Remarks = $"Cycle count variance posted: {row.VarianceQuantity:+#;-#;0}",
                MovedBy = userName,
                SourceType = "Cycle Count",
                MovementDate = now
            });
        }

        count.Status = CycleCount.PostedStatus;
        count.PostedAt = now;
        count.UpdatedAt = now;
        await AddLogAsync(id, "Posted", CycleCount.ApprovedStatus, $"Posted {varianceRows.Count} variance adjustments.");
        await _context.SaveChangesAsync();

        var adjustmentIds = await _context.InventoryAdjustments
            .Where(adjustment => adjustment.Remarks != null && adjustment.Remarks.StartsWith(count.CountNumber))
            .Select(adjustment => adjustment.Id)
            .ToListAsync();

        foreach (var adjustmentId in adjustmentIds)
        {
            _context.InventoryAdjustmentLogs.Add(new InventoryAdjustmentLog
            {
                AdjustmentId = adjustmentId,
                Action = "Auto Created",
                OldValue = count.CountNumber,
                NewValue = InventoryAdjustment.ApprovedStatus,
                UserId = userName,
                Timestamp = now
            });
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "Cycle count posted. Inventory, adjustments, stock movement, and audit logs were updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveCycleCounts)]
    public async Task<IActionResult> Reports(DateTime? dateFrom, DateTime? dateTo, string? quickFilter, string? countType, string? warehouse, string? product)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        ViewData["DateFilter"] = dateFilter;
        var counts = dateFilter.Apply(ApplyFilters(
            _context.CycleCounts
                .AsNoTracking()
                .Include(count => count.StockLocation)
                .Include(count => count.Items)
                    .ThenInclude(row => row.Item),
            product,
            null,
            countType,
            null,
            null), count => count.CreatedAt);

        if (!string.IsNullOrWhiteSpace(warehouse))
        {
            counts = counts.Where(count => count.Warehouse == warehouse ||
                (count.StockLocation != null && count.StockLocation.Warehouse == warehouse));
        }

        var rows = await counts.OrderByDescending(count => count.CreatedAt).ToListAsync();
        ViewBag.DateFrom = dateFilter.DateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateFilter.DateTo?.ToString("yyyy-MM-dd");
        ViewBag.CountType = countType;
        ViewBag.Warehouse = warehouse;
        ViewBag.Product = product;
        ViewBag.CountTypes = CycleCount.CountTypes;
        ViewBag.Warehouses = await GetWarehousesAsync();
        ViewBag.TotalVariance = rows.SelectMany(count => count.Items).Sum(row => row.VarianceQuantity);
        ViewBag.PositiveVariance = rows.SelectMany(count => count.Items).Where(row => row.VarianceQuantity > 0).Sum(row => row.VarianceQuantity);
        ViewBag.NegativeVariance = Math.Abs(rows.SelectMany(count => count.Items).Where(row => row.VarianceQuantity < 0).Sum(row => row.VarianceQuantity));
        ViewBag.MostAdjustedProducts = rows
            .SelectMany(count => count.Items)
            .Where(row => row.VarianceQuantity != 0)
            .GroupBy(row => row.Item?.Name ?? "Unknown")
            .Select(group => new { Product = group.Key, Variance = group.Sum(row => Math.Abs(row.VarianceQuantity)), Count = group.Count() })
            .OrderByDescending(row => row.Variance)
            .Take(6)
            .ToList();

        return View(rows);
    }

    [Authorize(Policy = AppPolicies.ApproveCycleCounts)]
    public async Task<IActionResult> Export(DateTime? dateFrom, DateTime? dateTo, string? quickFilter, string? countType, string? warehouse)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        var query = dateFilter.Apply(ApplyFilters(
            _context.CycleCounts.AsNoTracking().Include(count => count.StockLocation).Include(count => count.Items).ThenInclude(row => row.Item),
            null,
            null,
            countType,
            null,
            null), count => count.CreatedAt);

        if (!string.IsNullOrWhiteSpace(warehouse))
        {
            query = query.Where(count => count.Warehouse == warehouse || (count.StockLocation != null && count.StockLocation.Warehouse == warehouse));
        }

        var rows = await query.OrderByDescending(count => count.CreatedAt).ToListAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Count Number,Type,Status,Warehouse,Location,Item SKU,Item Name,System Qty,Physical Qty,Variance,Variance Category,Counted By,Approved By,Posted At");
        foreach (var count in rows)
        {
            foreach (var row in count.Items)
            {
                csv.AppendLine(string.Join(",",
                    Quote(count.CountNumber),
                    Quote(count.Type),
                    Quote(count.Status),
                    Quote(count.Warehouse),
                    Quote(row.StockLocation?.FullName ?? count.StockLocation?.FullName),
                    Quote(row.Item?.SKU),
                    Quote(row.Item?.Name),
                    row.SystemQuantity,
                    row.PhysicalQuantity ?? 0,
                    row.VarianceQuantity,
                    Quote(row.VarianceCategory),
                    Quote(row.CountedBy),
                    Quote(count.ApprovedBy),
                    Quote(count.PostedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))));
            }
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "cycle-count-report.csv");
    }

    private IQueryable<CycleCount> ApplyRoleScope(IQueryable<CycleCount> query)
    {
        if (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.WarehouseManager))
        {
            return query;
        }

        var username = User.Identity?.Name ?? string.Empty;
        return query.Where(count => count.CreatedBy == username ||
            (count.AssignedUsers != null && count.AssignedUsers.Contains(username)));
    }

    private bool CanView(CycleCount count)
    {
        return User.IsInRole(AppRoles.Admin) ||
            User.IsInRole(AppRoles.WarehouseManager) ||
            count.CreatedBy == User.Identity?.Name ||
            (!string.IsNullOrWhiteSpace(count.AssignedUsers) && count.AssignedUsers.Contains(User.Identity?.Name ?? string.Empty));
    }

    private static IQueryable<CycleCount> ApplyFilters(
        IQueryable<CycleCount> query,
        string? search,
        string? status,
        string? countType,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(count =>
                count.CountNumber.Contains(search) ||
                count.Type.Contains(search) ||
                (count.Warehouse != null && count.Warehouse.Contains(search)) ||
                (count.ProductCategory != null && count.ProductCategory.Contains(search)) ||
                (count.CreatedBy != null && count.CreatedBy.Contains(search)) ||
                (count.StockLocation != null && (count.StockLocation.Warehouse.Contains(search) || count.StockLocation.Zone.Contains(search))) ||
                count.Items.Any(row => row.Item != null && (row.Item.Name.Contains(search) || row.Item.SKU.Contains(search) || row.Item.Barcode.Contains(search))));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(count => count.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(countType))
        {
            query = query.Where(count => count.Type == countType);
        }

        if (dateFrom is not null)
        {
            query = query.Where(count => count.CreatedAt >= dateFrom.Value.Date);
        }

        if (dateTo is not null)
        {
            query = query.Where(count => count.CreatedAt < dateTo.Value.Date.AddDays(1));
        }

        return query;
    }

    private async Task LoadListsAsync()
    {
        ViewBag.CountTypes = new SelectList(CycleCount.CountTypes);
        ViewBag.StockLocations = new SelectList(
            await _context.StockLocations
                .Where(location => location.Status == "Active" && location.Warehouse != "Returns")
                .OrderBy(location => location.Warehouse)
                .ThenBy(location => location.Zone)
                .ToListAsync(),
            "Id",
            "FullName");
        ViewBag.Warehouses = new SelectList(await GetWarehousesAsync());
        ViewBag.Categories = new SelectList(await _context.Items
            .AsNoTracking()
            .Select(item => item.Category)
            .Distinct()
            .OrderBy(category => category)
            .ToListAsync());
    }

    private async Task<List<string>> GetWarehousesAsync()
    {
        return await _context.StockLocations
            .AsNoTracking()
            .Where(location => location.Status == "Active")
            .Select(location => location.Warehouse)
            .Distinct()
            .OrderBy(warehouse => warehouse)
            .ToListAsync();
    }

    private async Task AddLogAsync(int cycleCountId, string action, string? oldValue, string? newValue)
    {
        await _context.CycleCountLogs.AddAsync(new CycleCountLog
        {
            CycleCountId = cycleCountId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            UserId = User.Identity?.Name ?? "System",
            Timestamp = DateTime.UtcNow
        });
    }

    private async Task SetLocationStockAsync(int itemId, int locationId, int quantity, DateTime updatedAt)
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

        balance.Quantity = quantity;
        balance.UpdatedAt = updatedAt;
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

    private static string GenerateCountNumber()
    {
        return $"CC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
    }

    private static string GenerateAdjustmentNumber(string countNumber, int rowNumber)
    {
        return $"ADJ-{countNumber}-{rowNumber:000}";
    }

    private static HashSet<string> ParseSkuList(string? skuList)
    {
        return string.IsNullOrWhiteSpace(skuList)
            ? []
            : skuList
                .Split([',', '\n', '\r', '\t', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => value.ToUpperInvariant())
                .ToHashSet();
    }

    private static string ClassifyVariance(int systemQuantity, int varianceQuantity)
    {
        if (varianceQuantity == 0)
        {
            return "No Variance";
        }

        var absoluteVariance = Math.Abs(varianceQuantity);
        var variancePercent = systemQuantity == 0 ? 100 : (decimal)absoluteVariance / systemQuantity * 100;
        return absoluteVariance >= 5 || variancePercent >= 5 ? "Major Variance" : "Minor Variance";
    }

    private static string Quote(string? value)
    {
        return $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
    }
}
