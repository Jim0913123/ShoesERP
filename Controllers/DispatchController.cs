using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class DispatchController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public DispatchController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    [Authorize(Policy = AppPolicies.ViewDispatch)]
    public async Task<IActionResult> Index(string? search, string? quickFilter, DateTime? dateFrom, DateTime? dateTo, int pageNumber = 1)
    {
        var dateFilter = DateFilterViewModel.FromRequest(quickFilter, dateFrom, dateTo, "Dispatch Date");
        ViewData["DateFilter"] = dateFilter;
        ViewBag.Statuses = Dispatch.DeliveryStatuses;
        var allDispatches = dateFilter.Apply(WarehouseAccess.ApplyToDispatches(
            _context.Dispatches.AsNoTracking().Include(dispatch => dispatch.StockLocation),
            User), dispatch => dispatch.DispatchDate);
        ViewBag.TotalDispatches = await allDispatches.CountAsync();
        ViewBag.ActiveDispatches = await allDispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus != Dispatch.DeliveredStatus &&
            dispatch.DeliveryStatus != Dispatch.CancelledStatus &&
            dispatch.DeliveryStatus != Dispatch.RejectedStatus &&
            dispatch.DeliveryStatus != Dispatch.ReturnedStatus);
        ViewBag.PendingDispatches = await allDispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus == Dispatch.PendingStatus);
        ViewBag.ScheduledDispatches = await allDispatches.CountAsync(dispatch =>
            dispatch.DeliverySchedule != null &&
            dispatch.DeliveryStatus != Dispatch.DeliveredStatus &&
            dispatch.DeliveryStatus != Dispatch.CancelledStatus &&
            dispatch.DeliveryStatus != Dispatch.RejectedStatus &&
            dispatch.DeliveryStatus != Dispatch.ReturnedStatus);
        ViewBag.DeliveredDispatches = await allDispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus == Dispatch.DeliveredStatus);
        ViewBag.ExceptionDispatches = await allDispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus == Dispatch.CancelledStatus ||
            dispatch.DeliveryStatus == Dispatch.RejectedStatus ||
            dispatch.DeliveryStatus == Dispatch.ReturnedStatus);
        ViewBag.SuccessRate = await GetDeliverySuccessRate(allDispatches);
        ViewBag.AverageDispatchCost = await allDispatches.AnyAsync()
            ? await allDispatches.AverageAsync(dispatch => dispatch.DispatchCost)
            : 0;

        var dispatches = dateFilter.Apply(WarehouseAccess.ApplyToDispatches(_context.Dispatches
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.StockLocation)
            .AsQueryable(), User), dispatch => dispatch.DispatchDate);

        if (!string.IsNullOrWhiteSpace(search))
        {
            dispatches = dispatches.Where(dispatch =>
                dispatch.CustomerReference.Contains(search) ||
                (dispatch.TrackingNumber != null && dispatch.TrackingNumber.Contains(search)) ||
                (dispatch.RecipientName != null && dispatch.RecipientName.Contains(search)) ||
                (dispatch.RecipientContact != null && dispatch.RecipientContact.Contains(search)) ||
                (dispatch.DeliveryAddress != null && dispatch.DeliveryAddress.Contains(search)) ||
                (dispatch.ServiceType != null && dispatch.ServiceType.Contains(search)) ||
                (dispatch.ShippingMethod != null && dispatch.ShippingMethod.Contains(search)) ||
                dispatch.DeliveryStatus.Contains(search) ||
                (dispatch.AssignedPicker != null && dispatch.AssignedPicker.Contains(search)) ||
                (dispatch.AssignedPacker != null && dispatch.AssignedPacker.Contains(search)) ||
                (dispatch.DriverAssignment != null && dispatch.DriverAssignment.Contains(search)) ||
                (dispatch.VehicleAssignment != null && dispatch.VehicleAssignment.Contains(search)) ||
                (dispatch.Item != null && dispatch.Item.Name.Contains(search)) ||
                (dispatch.Item != null && dispatch.Item.SKU.Contains(search)) ||
                (dispatch.StockLocation != null && (
                    dispatch.StockLocation.Warehouse.Contains(search) ||
                    dispatch.StockLocation.Zone.Contains(search) ||
                    dispatch.StockLocation.Status.Contains(search))));
        }

        ViewData["Search"] = search;

        return View(await PaginatedList<Dispatch>.CreateAsync(dispatches.OrderByDescending(x => x.DispatchDate), pageNumber, 5));
    }

    [Authorize(Policy = AppPolicies.ViewDispatch)]
    public async Task<IActionResult> Details(int id)
    {
        var dispatch = await _context.Dispatches
            .AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (dispatch is null || !WarehouseAccess.CanAccessLocation(User, dispatch.StockLocation))
        {
            return NotFound();
        }

        return View(dispatch);
    }

    [Authorize(Policy = AppPolicies.RequestDispatch)]
    public async Task<IActionResult> Create()
    {
        await LoadLists();
        ViewBag.AvailableQuantity = null;
        return View(new Dispatch
        {
            DispatchDate = DateTime.Today,
            EstimatedDeliveryDate = DateTime.Today.AddDays(3),
            DeliverySchedule = DateTime.Today.AddDays(1),
            DeliveryStatus = Dispatch.PendingStatus,
            TrackingNumber = GenerateTrackingNumber(),
            Barcode = GenerateBarcode(),
            ServiceType = "Standard Delivery",
            ShippingMethod = "Standard Shipping",
            PaymentMode = "Prepaid",
            PickAccuracyRate = 100,
            PackagingMaterials = "Standard box, tape, waybill pouch",
            PackingChecklist = "Item checked; box sealed; label ready",
            LastScan = "Dispatch order created and stock reserved",
            CustomerNotification = "Customer notification pending"
        });
    }

    [Authorize(Policy = AppPolicies.RequestDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Dispatch dispatch)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            PrepareDispatchRequest(dispatch);
        }

        var item = await _context.Items.FindAsync(dispatch.ItemId);
        // no special normalization for StockLocationId; empty means no specific location
        int? availableQuantity = null;
        if (item is null)
        {
            ModelState.AddModelError(nameof(Dispatch.ItemId), "Please select an item.");
            ViewBag.AvailableQuantity = null;
        }
        else
        {
            availableQuantity = await GetAvailableQuantityAsync(dispatch.ItemId, dispatch.StockLocationId);
            if (availableQuantity.HasValue && availableQuantity.Value < dispatch.Quantity)
            {
                ModelState.AddModelError(nameof(Dispatch.Quantity), "Dispatch quantity is greater than available stock in the selected warehouse after reservations.");
            }

            ViewBag.AvailableQuantity = availableQuantity;
        }

        // If a specific stock location was chosen, validate it. If null, we treat as 'All locations' and allow.
        if (dispatch.StockLocationId.HasValue)
        {
            var locationExists = await _context.StockLocations
                .AnyAsync(location => location.Id == dispatch.StockLocationId.Value);
            if (!locationExists)
            {
                ModelState.AddModelError(nameof(Dispatch.StockLocationId), "Please select a valid warehouse location.");
            }
        }

        if (!Dispatch.DeliveryStatuses.Contains(dispatch.DeliveryStatus))
        {
            ModelState.AddModelError(nameof(Dispatch.DeliveryStatus), "Please select a valid delivery status.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists();
            return View(dispatch);
        }

        dispatch.DispatchDate = DateTime.UtcNow;
        dispatch.TrackingNumber = string.IsNullOrWhiteSpace(dispatch.TrackingNumber)
            ? GenerateTrackingNumber()
            : dispatch.TrackingNumber.Trim().ToUpperInvariant();
        dispatch.Barcode = string.IsNullOrWhiteSpace(dispatch.Barcode) ? GenerateBarcode() : dispatch.Barcode.Trim().ToUpperInvariant();
        dispatch.IsStockReserved = true;
        dispatch.IsStockDeducted = false;
        dispatch.LastScan = BuildLastScan(dispatch.DeliveryStatus, dispatch.StockLocationId);
        _context.Dispatches.Add(dispatch);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageDispatch)]
    public async Task<IActionResult> Edit(int id)
    {
        var dispatch = await _context.Dispatches
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (dispatch is null || !WarehouseAccess.CanAccessLocation(User, dispatch.StockLocation))
        {
            return NotFound();
        }

        await LoadLists();
        return View(dispatch);
    }

    [Authorize(Policy = AppPolicies.ManageDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Dispatch dispatch)
    {
        if (id != dispatch.Id)
        {
            return NotFound();
        }

        if (!Dispatch.DeliveryStatuses.Contains(dispatch.DeliveryStatus))
        {
            ModelState.AddModelError(nameof(Dispatch.DeliveryStatus), "Please select a valid delivery status.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists();
            return View(dispatch);
        }

        var existing = await _context.Dispatches
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (existing is null || !WarehouseAccess.CanAccessLocation(User, existing.StockLocation))
        {
            return NotFound();
        }

        if (dispatch.StockLocationId is null || !await _context.StockLocations.AnyAsync(location => location.Id == dispatch.StockLocationId.Value))
        {
            ModelState.AddModelError(nameof(Dispatch.StockLocationId), "Please select a valid warehouse location.");
            await LoadLists();
            return View(dispatch);
        }

        existing.CustomerReference = dispatch.CustomerReference;
        existing.TrackingNumber = dispatch.TrackingNumber;
        existing.RecipientName = dispatch.RecipientName;
        existing.RecipientContact = dispatch.RecipientContact;
        existing.DeliveryAddress = dispatch.DeliveryAddress;
        existing.ServiceType = dispatch.ServiceType;
        existing.ShippingMethod = dispatch.ShippingMethod;
        existing.PaymentMode = dispatch.PaymentMode;
        existing.CodAmount = dispatch.CodAmount;
        existing.ItemId = dispatch.ItemId;
        existing.StockLocationId = dispatch.StockLocationId;
        existing.Quantity = dispatch.Quantity;
        existing.EstimatedDeliveryDate = dispatch.EstimatedDeliveryDate;
        existing.AssignedPicker = dispatch.AssignedPicker;
        existing.AssignedPacker = dispatch.AssignedPacker;
        existing.Barcode = dispatch.Barcode;
        existing.IsPickConfirmed = dispatch.IsPickConfirmed;
        existing.PickAccuracyRate = dispatch.PickAccuracyRate;
        existing.IsPackingVerified = dispatch.IsPackingVerified;
        existing.PackageWeightKg = dispatch.PackageWeightKg;
        existing.PackagingMaterials = dispatch.PackagingMaterials;
        existing.PackingChecklist = dispatch.PackingChecklist;
        existing.IsLabelPrinted = dispatch.IsLabelPrinted;
        existing.VehicleAssignment = dispatch.VehicleAssignment;
        existing.DriverAssignment = dispatch.DriverAssignment;
        existing.RoutePlan = dispatch.RoutePlan;
        existing.DeliverySchedule = dispatch.DeliverySchedule;
        existing.DeliveryNotes = dispatch.DeliveryNotes;
        existing.GpsLocation = dispatch.GpsLocation;
        existing.CustomerNotification = dispatch.CustomerNotification;
        existing.IsDeliveryConfirmed = dispatch.IsDeliveryConfirmed;
        existing.HasDigitalSignature = dispatch.HasDigitalSignature;
        existing.PhotoProofReference = dispatch.PhotoProofReference;
        existing.DeliveryTimestamp = dispatch.DeliveryTimestamp;
        existing.CustomerConfirmation = dispatch.CustomerConfirmation;
        existing.ReturnReason = dispatch.ReturnReason;
        existing.HasDamagedGoods = dispatch.HasDamagedGoods;
        existing.IsRestocked = dispatch.IsRestocked;
        existing.DispatchCost = dispatch.DispatchCost;

        await ApplyStatusAsync(existing, dispatch.DeliveryStatus);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.DispatchStaff)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string deliveryStatus)
    {
        if (!DispatchWorkflowStatuses.Contains(deliveryStatus))
        {
            return BadRequest();
        }

        var dispatch = await _context.Dispatches
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (dispatch is null || !WarehouseAccess.CanAccessLocation(User, dispatch.StockLocation))
        {
            return NotFound();
        }

        if (dispatch.DeliveryStatus is Dispatch.PendingStatus or Dispatch.RejectedStatus or Dispatch.CancelledStatus or Dispatch.ReturnedStatus)
        {
            return BadRequest();
        }

        await ApplyStatusAsync(dispatch, deliveryStatus);

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.RequestDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadStatusPhoto(int id, IFormFile statusPhoto)
    {
        if (statusPhoto is null || statusPhoto.Length == 0)
        {
            TempData["Error"] = "Please choose an image to upload.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (statusPhoto.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "Image must be 5 MB or smaller.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };
        var extension = Path.GetExtension(statusPhoto.FileName);
        if (!allowedExtensions.Contains(extension))
        {
            TempData["Error"] = "Only JPG, PNG, or WEBP images are allowed.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var dispatch = await _context.Dispatches
            .Include(x => x.StockLocation)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (dispatch is null || !WarehouseAccess.CanAccessLocation(User, dispatch.StockLocation))
        {
            return NotFound();
        }

        var uploadDirectory = Path.Combine(_environment.WebRootPath, "uploads", "dispatch", id.ToString());
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(uploadDirectory, fileName);
        await using (var stream = System.IO.File.Create(filePath))
        {
            await statusPhoto.CopyToAsync(stream);
        }

        dispatch.PhotoProofReference = $"/uploads/dispatch/{id}/{fileName}";
        dispatch.LastScan = $"Status photo uploaded for {dispatch.DeliveryStatus}";
        await _context.SaveChangesAsync();

        TempData["Success"] = "Status photo uploaded.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = AppPolicies.ManageDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var dispatch = await _context.Dispatches.FindAsync(id);
        if (dispatch is null)
        {
            return NotFound();
        }

        if (dispatch.DeliveryStatus != Dispatch.PendingStatus)
        {
            return BadRequest();
        }

        await ApplyStatusAsync(dispatch, Dispatch.ApprovedStatus);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var dispatch = await _context.Dispatches.FindAsync(id);
        if (dispatch is null)
        {
            return NotFound();
        }

        if (dispatch.DeliveryStatus != Dispatch.PendingStatus)
        {
            return BadRequest();
        }

        await ApplyStatusAsync(dispatch, Dispatch.RejectedStatus);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = AppPolicies.ManageDispatch)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var dispatch = await _context.Dispatches.FindAsync(id);
        if (dispatch is null)
        {
            return NotFound();
        }

        await ApplyStatusAsync(dispatch, Dispatch.CancelledStatus);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists()
    {
        ViewBag.Items = new SelectList(await _context.Items.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), "Id", "Name");
        ViewBag.Statuses = new SelectList(Dispatch.DeliveryStatuses);
        ViewBag.ServiceTypes = new SelectList(new[] { "Standard Delivery", "Express Delivery", "Customer Pickup", "COD Delivery" });
        ViewBag.ShippingMethods = new SelectList(new[] { "Standard Shipping", "Express Shipping", "Same-Day Delivery", "Store Pickup", "Courier", "Freight" });
        ViewBag.PaymentModes = new SelectList(new[] { "Prepaid", "Collect", "COD" });
        ViewBag.Pickers = new SelectList(new[] { "Picker A", "Picker B", "Picker C", "Warehouse Lead" });
        ViewBag.Packers = new SelectList(new[] { "Packer A", "Packer B", "Packer C", "Packing Lead" });
        ViewBag.Drivers = new SelectList(new[] { "Driver A", "Driver B", "Driver C", "Third-party Courier" });
        ViewBag.Vehicles = new SelectList(new[] { "Motorcycle 01", "Van 01", "Van 02", "Courier Partner" });
        ViewBag.StockLocations = new SelectList(
            await _context.StockLocations
                .Where(x => x.Status == "Active" && x.Warehouse != "Returns")
                .OrderBy(x => x.Zone)
                .ToListAsync(),
            "Id",
            "FullName");
    }

    private static string GenerateTrackingNumber()
    {
        return $"DSP-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
    }

    private static string GenerateBarcode()
    {
        return $"BC-{DateTime.UtcNow:MMddHHmm}-{Random.Shared.Next(1000, 9999)}";
    }

    private static async Task<decimal> GetDeliverySuccessRate(IQueryable<Dispatch> dispatches)
    {
        var closedCount = await dispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus == Dispatch.DeliveredStatus ||
            dispatch.DeliveryStatus == Dispatch.ReturnedStatus ||
            dispatch.DeliveryStatus == Dispatch.RejectedStatus ||
            dispatch.DeliveryStatus == Dispatch.CancelledStatus);

        if (closedCount == 0)
        {
            return 0;
        }

        var deliveredCount = await dispatches.CountAsync(dispatch =>
            dispatch.DeliveryStatus == Dispatch.DeliveredStatus);

        return Math.Round(deliveredCount * 100m / closedCount, 1);
    }

    private async Task<int> GetAvailableQuantityAsync(int itemId, int? stockLocationId)
    {
        var itemQuantity = stockLocationId is null
            ? await _context.Items
                .Where(item => item.Id == itemId)
                .Select(item => item.Quantity)
                .FirstOrDefaultAsync()
            : await _context.ItemStockLocations
                .Where(stock => stock.ItemId == itemId && stock.StockLocationId == stockLocationId.Value)
                .Select(stock => stock.Quantity)
                .FirstOrDefaultAsync();

        var reservedQuantity = await _context.Dispatches
            .Where(dispatch =>
                dispatch.ItemId == itemId &&
                (!stockLocationId.HasValue || dispatch.StockLocationId == stockLocationId.Value) &&
                dispatch.IsStockReserved &&
                !dispatch.IsStockDeducted &&
                dispatch.DeliveryStatus != Dispatch.CancelledStatus &&
                dispatch.DeliveryStatus != Dispatch.RejectedStatus &&
                dispatch.DeliveryStatus != Dispatch.ReturnedStatus)
            .SumAsync(dispatch => dispatch.Quantity);

        return itemQuantity - reservedQuantity;
    }

    [Authorize(Policy = AppPolicies.RequestDispatch)]
    [HttpGet]
    public async Task<IActionResult> GetAvailable(int itemId, int? stockLocationId)
    {
        if (itemId <= 0)
        {
            return Json(new { available = (int?)null });
        }

        // no special normalization here; missing stockLocationId means aggregate across locations

        var available = await GetAvailableQuantityAsync(itemId, stockLocationId);
        return Json(new { available });
    }

    private async Task ApplyStatusAsync(Dispatch dispatch, string status)
    {
        dispatch.DeliveryStatus = status;
        dispatch.LastScan = BuildLastScan(status, dispatch.StockLocationId);

        if (status == Dispatch.ApprovedStatus && dispatch.ApprovedAt is null)
        {
            dispatch.ApprovedAt = DateTime.UtcNow;
        }

        if (status is Dispatch.ReadyForDispatchStatus or Dispatch.InTransitStatus or Dispatch.DeliveredStatus)
        {
            await DeductStockAsync(dispatch);
        }

        if (status == Dispatch.DeliveredStatus)
        {
            dispatch.IsDeliveryConfirmed = true;
            dispatch.DeliveryTimestamp ??= DateTime.UtcNow;
            dispatch.EstimatedDeliveryDate ??= DateTime.UtcNow;
            dispatch.CustomerConfirmation ??= "Customer confirmed delivery";
        }

        if (status is Dispatch.CancelledStatus or Dispatch.RejectedStatus)
        {
            dispatch.CancelledAt = DateTime.UtcNow;
            dispatch.IsStockReserved = false;
        }

        if (status == Dispatch.ReturnedStatus && dispatch.IsStockDeducted && !dispatch.HasDamagedGoods && !dispatch.IsRestocked)
        {
            var item = await _context.Items.FindAsync(dispatch.ItemId);
            if (item is not null)
            {
                item.Quantity += dispatch.Quantity;
                if (dispatch.StockLocationId is not null)
                {
                    await AddLocationStockAsync(dispatch.ItemId, dispatch.StockLocationId.Value, dispatch.Quantity, DateTime.UtcNow);
                }
                dispatch.IsRestocked = true;
                _context.StockMovements.Add(new StockMovement
                {
                    ItemId = dispatch.ItemId,
                    StockLocationId = dispatch.StockLocationId,
                    Type = "Return",
                    Quantity = dispatch.Quantity,
                    Reference = dispatch.CustomerReference,
                    Remarks = "Returned dispatch restocked",
                    MovementDate = DateTime.UtcNow
                });
            }
        }
    }

    private static readonly string[] DispatchWorkflowStatuses =
    [
        Dispatch.ApprovedStatus,
        Dispatch.PickingStatus,
        Dispatch.PackingStatus,
        Dispatch.ReadyForDispatchStatus,
        Dispatch.InTransitStatus,
        Dispatch.DeliveredStatus
    ];

    private static void PrepareDispatchRequest(Dispatch dispatch)
    {
        dispatch.DeliveryStatus = Dispatch.PendingStatus;
        dispatch.AssignedPicker = null;
        dispatch.AssignedPacker = null;
        dispatch.IsPickConfirmed = false;
        dispatch.PickAccuracyRate = 0;
        dispatch.IsPackingVerified = false;
        dispatch.PackageWeightKg = 0;
        dispatch.PackagingMaterials = null;
        dispatch.PackingChecklist = null;
        dispatch.IsLabelPrinted = false;
        dispatch.VehicleAssignment = null;
        dispatch.DriverAssignment = null;
        dispatch.RoutePlan = null;
        dispatch.DeliveryNotes = null;
        dispatch.GpsLocation = null;
        dispatch.CustomerNotification = "Customer notification pending";
        dispatch.IsDeliveryConfirmed = false;
        dispatch.HasDigitalSignature = false;
        dispatch.PhotoProofReference = null;
        dispatch.DeliveryTimestamp = null;
        dispatch.CustomerConfirmation = null;
        dispatch.ReturnReason = null;
        dispatch.HasDamagedGoods = false;
        dispatch.IsRestocked = false;
        dispatch.DispatchCost = 0;
        dispatch.ApprovedAt = null;
        dispatch.CancelledAt = null;
    }

    private async Task DeductStockAsync(Dispatch dispatch)
    {
        if (dispatch.IsStockDeducted)
        {
            return;
        }

        var item = await _context.Items.FindAsync(dispatch.ItemId);
        if (item is null)
        {
            return;
        }

        item.Quantity = Math.Max(0, item.Quantity - dispatch.Quantity);
        if (dispatch.StockLocationId is not null)
        {
            var balance = await _context.ItemStockLocations
                .FirstOrDefaultAsync(stock => stock.ItemId == dispatch.ItemId && stock.StockLocationId == dispatch.StockLocationId.Value);

            if (balance is not null)
            {
                balance.Quantity = Math.Max(0, balance.Quantity - dispatch.Quantity);
                balance.UpdatedAt = DateTime.UtcNow;
            }
        }
        dispatch.IsStockDeducted = true;
        dispatch.IsStockReserved = false;

        _context.StockMovements.Add(new StockMovement
        {
            ItemId = dispatch.ItemId,
            StockLocationId = dispatch.StockLocationId,
            Type = "Dispatch",
            Quantity = dispatch.Quantity,
            Reference = dispatch.CustomerReference,
            DestinationRecipient = dispatch.RecipientName,
            MovedBy = User.Identity?.Name ?? "System",
            Remarks = "Automatic stock deduction after dispatch",
            MovementDate = DateTime.UtcNow
        });
    }

    private static string BuildLastScan(string status, int? stockLocationId)
    {
        var place = stockLocationId is null ? "dispatch desk" : "assigned warehouse";
        return status switch
        {
            Dispatch.PendingStatus => "Dispatch order created and pending approval",
            Dispatch.ApprovedStatus => "Dispatch order approved and ready for picking",
            Dispatch.PickingStatus => $"Picker assigned and collecting items from {place}",
            Dispatch.PackingStatus => "Packing verification and label preparation in progress",
            Dispatch.ReadyForDispatchStatus => "Package verified, labeled, and ready for dispatch",
            Dispatch.InTransitStatus => "Parcel is moving through the delivery network",
            Dispatch.DeliveredStatus => "Parcel delivered to recipient",
            Dispatch.ReturnedStatus => "Parcel returned for review",
            Dispatch.RejectedStatus => "Dispatch request rejected by admin",
            Dispatch.CancelledStatus => "Shipment cancelled",
            _ => "Shipment updated"
        };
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
