using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class AdjustmentsController : Controller
{
    private const int LargeAdjustmentThreshold = 20;
    private readonly ApplicationDbContext _context;

    public AdjustmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize(Policy = AppPolicies.ManageAdjustments)]
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        string? adjustmentType,
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        ViewData["DateFilter"] = dateFilter;
        var adjustments = ApplyRoleScope(_context.InventoryAdjustments
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.StockLocation));

        adjustments = dateFilter.Apply(ApplyFilters(adjustments, search, status, adjustmentType, null, null), adjustment => adjustment.CreatedAt);

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        ViewData["AdjustmentType"] = adjustmentType;
        ViewData["DateFrom"] = dateFilter.DateFrom?.ToString("yyyy-MM-dd");
        ViewData["DateTo"] = dateFilter.DateTo?.ToString("yyyy-MM-dd");
        ViewBag.AdjustmentTypes = InventoryAdjustment.AdjustmentTypes;
        ViewBag.Statuses = InventoryAdjustment.ApprovalStatuses;
        var scopedAdjustments = dateFilter.Apply(ApplyRoleScope(_context.InventoryAdjustments.AsNoTracking()), adjustment => adjustment.CreatedAt);
        ViewBag.TotalToday = await scopedAdjustments.CountAsync();
        ViewBag.InventoryGains = await scopedAdjustments.Where(adjustment => adjustment.Status == InventoryAdjustment.ApprovedStatus && adjustment.AdjustmentQuantity > 0).SumAsync(adjustment => (int?)adjustment.AdjustmentQuantity) ?? 0;
        ViewBag.InventoryLosses = Math.Abs(await scopedAdjustments.Where(adjustment => adjustment.Status == InventoryAdjustment.ApprovedStatus && adjustment.AdjustmentQuantity < 0).SumAsync(adjustment => (int?)adjustment.AdjustmentQuantity) ?? 0);
        ViewBag.PendingApprovals = await scopedAdjustments.CountAsync(adjustment => adjustment.Status == InventoryAdjustment.PendingApprovalStatus);
        ViewBag.DamagedStockValue = await scopedAdjustments
            .Where(adjustment => adjustment.Status == InventoryAdjustment.ApprovedStatus && adjustment.Type == InventoryAdjustment.DamagedItemsType)
            .Include(adjustment => adjustment.Item)
            .SumAsync(adjustment => adjustment.Item == null ? 0 : Math.Abs(adjustment.AdjustmentQuantity) * adjustment.Item.Price);
        ViewBag.MostAdjustedProducts = await scopedAdjustments
            .Include(adjustment => adjustment.Item)
            .Where(adjustment => adjustment.Status == InventoryAdjustment.ApprovedStatus)
            .GroupBy(adjustment => new { adjustment.ItemId, adjustment.Item!.Name })
            .Select(group => new { Product = group.Key.Name, Count = group.Count() })
            .OrderByDescending(row => row.Count)
            .Take(5)
            .ToListAsync();

        return View(await PaginatedList<InventoryAdjustment>.CreateAsync(
            adjustments.OrderByDescending(x => x.CreatedAt),
            pageNumber,
            5));
    }

    [Authorize(Policy = AppPolicies.ManageAdjustments)]
    public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new InventoryAdjustment
        {
            AdjustmentNumber = GenerateAdjustmentNumber(),
            AdjustmentDate = DateTime.Today,
            Status = InventoryAdjustment.DraftStatus
        });
    }

    [Authorize(Policy = AppPolicies.ManageAdjustments)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InventoryAdjustment adjustment, string submitAction = "submit")
    {
        var item = await _context.Items.FindAsync(adjustment.ItemId);
        var locationExists = adjustment.StockLocationId is not null &&
            await _context.StockLocations.AnyAsync(location => location.Id == adjustment.StockLocationId);

        if (item is null)
        {
            ModelState.AddModelError(nameof(InventoryAdjustment.ItemId), "Product must exist.");
        }

        if (!locationExists)
        {
            ModelState.AddModelError(nameof(InventoryAdjustment.StockLocationId), "Warehouse location must exist.");
        }

        if (string.IsNullOrWhiteSpace(adjustment.Reason))
        {
            ModelState.AddModelError(nameof(InventoryAdjustment.Reason), "Reason is mandatory.");
        }

        if (!InventoryAdjustment.AdjustmentTypes.Contains(adjustment.Type))
        {
            ModelState.AddModelError(nameof(InventoryAdjustment.Type), "Please select a valid adjustment type.");
        }

        if (item is not null)
        {
            adjustment.SystemQuantity = await GetLocationQuantityAsync(adjustment.ItemId, adjustment.StockLocationId);
            adjustment.AdjustmentQuantity = adjustment.PhysicalQuantity - adjustment.SystemQuantity;
            if (adjustment.PhysicalQuantity < 0)
            {
                ModelState.AddModelError(nameof(InventoryAdjustment.PhysicalQuantity), "Physical count cannot be negative.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadLists();
            return View(adjustment);
        }

        adjustment.AdjustmentNumber = string.IsNullOrWhiteSpace(adjustment.AdjustmentNumber)
            ? GenerateAdjustmentNumber()
            : adjustment.AdjustmentNumber.Trim().ToUpperInvariant();
        adjustment.Status = submitAction == "draft" ? InventoryAdjustment.DraftStatus : InventoryAdjustment.PendingApprovalStatus;
        adjustment.CreatedBy = User.Identity?.Name ?? "System";
        adjustment.CreatedAt = DateTime.UtcNow;
        adjustment.UpdatedAt = DateTime.UtcNow;
        adjustment.AdjustmentDate = DateTime.UtcNow;

        _context.InventoryAdjustments.Add(adjustment);
        await _context.SaveChangesAsync();
        await AddLogAsync(adjustment.Id, adjustment.Status == InventoryAdjustment.DraftStatus ? "Draft Created" : "Submitted", null, adjustment.Status);
        await _context.SaveChangesAsync();

        TempData["Success"] = adjustment.Status == InventoryAdjustment.PendingApprovalStatus
            ? "Adjustment submitted. Supervisor approval is required before stock changes."
            : "Adjustment saved as draft.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageAdjustments)]
    public async Task<IActionResult> Details(int id)
    {
        var adjustment = await _context.InventoryAdjustments
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (adjustment is null || !CanView(adjustment))
        {
            return NotFound();
        }

        ViewBag.Logs = await _context.InventoryAdjustmentLogs
            .AsNoTracking()
            .Where(log => log.AdjustmentId == id)
            .OrderByDescending(log => log.Timestamp)
            .ToListAsync();

        return View(adjustment);
    }

    [Authorize(Policy = AppPolicies.ApproveAdjustments)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adjustment = await _context.InventoryAdjustments
            .Include(x => x.Item)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (adjustment is null)
        {
            return NotFound();
        }

        if (adjustment.Status != InventoryAdjustment.PendingApprovalStatus)
        {
            TempData["Error"] = "Only pending adjustments can be approved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (adjustment.Item is null)
        {
            TempData["Error"] = "Product no longer exists.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (adjustment.PhysicalQuantity < 0)
        {
            TempData["Error"] = "Approval blocked because stock would become negative.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var oldQuantity = await GetLocationQuantityAsync(adjustment.ItemId, adjustment.StockLocationId);
        adjustment.SystemQuantity = oldQuantity;
        adjustment.AdjustmentQuantity = adjustment.PhysicalQuantity - oldQuantity;

        adjustment.Item.Quantity = Math.Max(0, adjustment.Item.Quantity + adjustment.AdjustmentQuantity);
        adjustment.Item.CurrentStockLocationId = adjustment.StockLocationId;
        adjustment.Item.LastMovementAt = DateTime.UtcNow;
        adjustment.Item.LastMovedBy = User.Identity?.Name ?? "System";
        if (adjustment.StockLocationId is not null)
        {
            await SetLocationStockAsync(adjustment.ItemId, adjustment.StockLocationId.Value, adjustment.PhysicalQuantity, DateTime.UtcNow);
        }

        adjustment.Status = InventoryAdjustment.ApprovedStatus;
        adjustment.ApprovedBy = User.Identity?.Name ?? "System";
        adjustment.ApprovedAt = DateTime.UtcNow;
        adjustment.UpdatedAt = DateTime.UtcNow;

        _context.StockMovements.Add(new StockMovement
        {
            ItemId = adjustment.ItemId,
            StockLocationId = adjustment.StockLocationId,
            Type = adjustment.AdjustmentQuantity >= 0 ? "Adjustment In" : "Adjustment Out",
            Quantity = Math.Abs(adjustment.AdjustmentQuantity),
            Reference = adjustment.AdjustmentNumber,
            Remarks = $"{adjustment.Type}: {adjustment.Reason}",
            MovedBy = adjustment.ApprovedBy,
            SourceType = "Inventory Adjustment",
            MovementDate = DateTime.UtcNow
        });

        await AddLogAsync(adjustment.Id, "Approved", oldQuantity.ToString(), adjustment.PhysicalQuantity.ToString());
        await _context.SaveChangesAsync();
        TempData["Success"] = "Adjustment approved and inventory updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveAdjustments)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var adjustment = await _context.InventoryAdjustments.FindAsync(id);
        if (adjustment is null)
        {
            return NotFound();
        }

        if (adjustment.Status != InventoryAdjustment.PendingApprovalStatus)
        {
            TempData["Error"] = "Only pending adjustments can be rejected.";
            return RedirectToAction(nameof(Details), new { id });
        }

        adjustment.Status = InventoryAdjustment.RejectedStatus;
        adjustment.ApprovedBy = User.Identity?.Name ?? "System";
        adjustment.ApprovedAt = DateTime.UtcNow;
        adjustment.UpdatedAt = DateTime.UtcNow;
        adjustment.Remarks = string.IsNullOrWhiteSpace(rejectionReason)
            ? adjustment.Remarks
            : $"{adjustment.Remarks} Rejection: {rejectionReason}".Trim();

        await AddLogAsync(adjustment.Id, "Rejected", InventoryAdjustment.PendingApprovalStatus, rejectionReason ?? InventoryAdjustment.RejectedStatus);
        await _context.SaveChangesAsync();
        TempData["Error"] = "Adjustment rejected. Inventory was not updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ApproveAdjustments)]
    public async Task<IActionResult> Reports(string? adjustmentType, string? quickFilter, DateTime? dateFrom, DateTime? dateTo)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        ViewData["DateFilter"] = dateFilter;
        var query = dateFilter.Apply(ApplyFilters(
            _context.InventoryAdjustments.AsNoTracking().Include(x => x.Item).Include(x => x.StockLocation),
            null,
            InventoryAdjustment.ApprovedStatus,
            adjustmentType,
            null,
            null), adjustment => adjustment.CreatedAt);

        var adjustments = await query.OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt).ToListAsync();
        ViewBag.AdjustmentType = adjustmentType;
        ViewBag.DateFrom = dateFilter.DateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateFilter.DateTo?.ToString("yyyy-MM-dd");
        ViewBag.AdjustmentTypes = InventoryAdjustment.AdjustmentTypes;
        return View(adjustments);
    }

    [Authorize(Policy = AppPolicies.ApproveAdjustments)]
    public async Task<IActionResult> Export(string? adjustmentType, string? quickFilter, DateTime? dateFrom, DateTime? dateTo, string format = "csv")
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Created Date");
        var query = dateFilter.Apply(ApplyFilters(
            _context.InventoryAdjustments.AsNoTracking().Include(x => x.Item).Include(x => x.StockLocation),
            null,
            null,
            adjustmentType,
            null,
            null), adjustment => adjustment.CreatedAt);

        var rows = await query.OrderByDescending(x => x.CreatedAt).ToListAsync();
        if (format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
        {
            return File(BuildSimplePdf(rows), "application/pdf", "inventory-adjustments.pdf");
        }

        var csv = new StringBuilder();
        csv.AppendLine("Adjustment Number,Date,Product,Warehouse Place,System Qty,Physical Qty,Difference,Type,Reason,Status,Created By,Approved By");
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(",", Quote(row.AdjustmentNumber), Quote(row.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")), Quote(row.Item?.Name), Quote(row.StockLocation?.FullName), row.SystemQuantity, row.PhysicalQuantity, row.AdjustmentQuantity, Quote(row.Type), Quote(row.Reason), Quote(row.Status), Quote(row.CreatedBy), Quote(row.ApprovedBy)));
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "inventory-adjustments.csv");
    }

    private IQueryable<InventoryAdjustment> ApplyRoleScope(IQueryable<InventoryAdjustment> query)
    {
        if (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.WarehouseManager))
        {
            return query;
        }

        var username = User.Identity?.Name ?? string.Empty;
        return query.Where(adjustment => adjustment.CreatedBy == username);
    }

    private bool CanView(InventoryAdjustment adjustment)
    {
        return User.IsInRole(AppRoles.Admin) ||
            User.IsInRole(AppRoles.WarehouseManager) ||
            adjustment.CreatedBy == User.Identity?.Name;
    }

    private static IQueryable<InventoryAdjustment> ApplyFilters(
        IQueryable<InventoryAdjustment> query,
        string? search,
        string? status,
        string? adjustmentType,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(adjustment =>
                adjustment.AdjustmentNumber.Contains(search) ||
                adjustment.Type.Contains(search) ||
                adjustment.Reason.Contains(search) ||
                (adjustment.Remarks != null && adjustment.Remarks.Contains(search)) ||
                (adjustment.CreatedBy != null && adjustment.CreatedBy.Contains(search)) ||
                (adjustment.Item != null && adjustment.Item.Name.Contains(search)) ||
                (adjustment.Item != null && adjustment.Item.SKU.Contains(search)) ||
                (adjustment.StockLocation != null && (
                    adjustment.StockLocation.Warehouse.Contains(search) ||
                    adjustment.StockLocation.Zone.Contains(search))));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(adjustment => adjustment.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(adjustmentType))
        {
            query = query.Where(adjustment => adjustment.Type == adjustmentType);
        }

        if (dateFrom is not null)
        {
            query = query.Where(adjustment => adjustment.CreatedAt >= dateFrom.Value.Date);
        }

        if (dateTo is not null)
        {
            query = query.Where(adjustment => adjustment.CreatedAt < dateTo.Value.Date.AddDays(1));
        }

        return query;
    }

    private async Task LoadLists()
    {
        ViewBag.Items = new SelectList(await _context.Items.OrderBy(x => x.Name).ToListAsync(), "Id", "Name");
        ViewBag.ItemSnapshots = await _context.Items
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.SKU, x.Quantity })
            .ToListAsync();
        ViewBag.LocationStockSnapshots = await _context.ItemStockLocations
            .AsNoTracking()
            .OrderBy(stock => stock.ItemId)
            .ThenBy(stock => stock.StockLocationId)
            .Select(stock => new { stock.ItemId, stock.StockLocationId, stock.Quantity })
            .ToListAsync();
        ViewBag.StockLocations = new SelectList(
            await _context.StockLocations
                .Where(x => x.Status == "Active" && x.Warehouse != "Returns")
                .OrderBy(x => x.Warehouse)
                .ThenBy(x => x.Zone)
                .ToListAsync(),
            "Id",
            "FullName");
        ViewBag.AdjustmentTypes = new SelectList(InventoryAdjustment.AdjustmentTypes);
    }

    private async Task AddLogAsync(int adjustmentId, string action, string? oldValue, string? newValue)
    {
        await _context.InventoryAdjustmentLogs.AddAsync(new InventoryAdjustmentLog
        {
            AdjustmentId = adjustmentId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            UserId = User.Identity?.Name ?? "System",
            Timestamp = DateTime.UtcNow
        });
    }

    private async Task<int> GetLocationQuantityAsync(int itemId, int? locationId)
    {
        if (locationId is null)
        {
            return await _context.Items
                .Where(item => item.Id == itemId)
                .Select(item => item.Quantity)
                .FirstOrDefaultAsync();
        }

        return await _context.ItemStockLocations
            .Where(stock => stock.ItemId == itemId && stock.StockLocationId == locationId.Value)
            .Select(stock => stock.Quantity)
            .FirstOrDefaultAsync();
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

    private static string GenerateAdjustmentNumber()
    {
        return $"ADJ-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
    }

    private static string Quote(string? value)
    {
        return $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
    }

    private static byte[] BuildSimplePdf(List<InventoryAdjustment> rows)
    {
        var lines = new List<string>
        {
            "Inventory Adjustment Report",
            $"Generated: {DateTime.Now:g}",
            $"Records: {rows.Count}",
            ""
        };

        lines.AddRange(rows.Take(32).Select(row =>
            $"{row.AdjustmentNumber} | {row.Item?.SKU} | {row.Type} | {row.AdjustmentQuantity:+#;-#;0} | {row.Status}"));

        var content = new StringBuilder();
        content.AppendLine("BT");
        content.AppendLine("/F1 12 Tf");
        content.AppendLine("50 780 Td");

        foreach (var line in lines)
        {
            content.AppendLine($"({EscapePdfText(line)}) Tj");
            content.AppendLine("0 -18 Td");
        }

        content.AppendLine("ET");
        var stream = Encoding.ASCII.GetBytes(content.ToString());

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {stream.Length} >>\nstream\n{content}endstream"
        };

        var pdf = new StringBuilder();
        pdf.AppendLine("%PDF-1.4");
        var offsets = new List<int> { 0 };

        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.AppendLine($"{index + 1} 0 obj");
            pdf.AppendLine(objects[index]);
            pdf.AppendLine("endobj");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.AppendLine("xref");
        pdf.AppendLine($"0 {objects.Count + 1}");
        pdf.AppendLine("0000000000 65535 f ");
        foreach (var offset in offsets.Skip(1))
        {
            pdf.AppendLine($"{offset:0000000000} 00000 n ");
        }

        pdf.AppendLine("trailer");
        pdf.AppendLine($"<< /Size {objects.Count + 1} /Root 1 0 R >>");
        pdf.AppendLine("startxref");
        pdf.AppendLine(xrefOffset.ToString());
        pdf.AppendLine("%%EOF");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static string EscapePdfText(string value)
    {
        return value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
