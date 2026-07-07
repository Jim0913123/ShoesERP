using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Models;

namespace RedondoMvcapp.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await SeedItemsAsync(context);
        await EnsureLowStockAlertsAsync(context);
        await SeedLocationsAsync(context);
        await SeedSuppliersAsync(context);
        await context.SaveChangesAsync();

        await SeedStockMovementsAsync(context);
        await EnsureItemStockLocationsAsync(context);
        await SeedDispatchesAsync(context);
        await SeedAdjustmentsAsync(context);
        await context.SaveChangesAsync();
    }

    private static async Task SeedItemsAsync(ApplicationDbContext context)
    {
        var existingCount = await context.Items.CountAsync();
        if (existingCount >= 10)
        {
            return;
        }

        var sampleItems = new[]
        {
            new Item { Name = "Air Runner Classic", SKU = "SEED-SHOE-001", Brand = "Nike", Category = "Running", Size = "8", Color = "Black", Price = 3499, Quantity = 42, ReorderLevel = 10, Status = "Active" },
            new Item { Name = "Court Street Low", SKU = "SEED-SHOE-002", Brand = "Adidas", Category = "Casual", Size = "9", Color = "White", Price = 2899, Quantity = 36, ReorderLevel = 8, Status = "Active" },
            new Item { Name = "Trail Grip Pro", SKU = "SEED-SHOE-003", Brand = "Merrell", Category = "Outdoor", Size = "10", Color = "Olive", Price = 4299, Quantity = 28, ReorderLevel = 7, Status = "Active" },
            new Item { Name = "Velocity Knit", SKU = "SEED-SHOE-004", Brand = "Puma", Category = "Training", Size = "8.5", Color = "Blue", Price = 3199, Quantity = 31, ReorderLevel = 9, Status = "Active" },
            new Item { Name = "Heritage Canvas", SKU = "SEED-SHOE-005", Brand = "Converse", Category = "Casual", Size = "7", Color = "Red", Price = 2399, Quantity = 24, ReorderLevel = 6, Status = "Active" },
            new Item { Name = "Urban Flex", SKU = "SEED-SHOE-006", Brand = "New Balance", Category = "Lifestyle", Size = "11", Color = "Gray", Price = 3799, Quantity = 33, ReorderLevel = 10, Status = "Active" },
            new Item { Name = "Sprint Lite", SKU = "SEED-SHOE-007", Brand = "Asics", Category = "Running", Size = "9.5", Color = "Green", Price = 3999, Quantity = 27, ReorderLevel = 8, Status = "Active" },
            new Item { Name = "Daily Walk", SKU = "SEED-SHOE-008", Brand = "Skechers", Category = "Walking", Size = "6", Color = "Navy", Price = 2699, Quantity = 38, ReorderLevel = 9, Status = "Active" },
            new Item { Name = "Hoop Master", SKU = "SEED-SHOE-009", Brand = "Jordan", Category = "Basketball", Size = "10.5", Color = "Black/Red", Price = 5899, Quantity = 22, ReorderLevel = 6, Status = "Active" },
            new Item { Name = "Office Comfort", SKU = "SEED-SHOE-010", Brand = "Hush Puppies", Category = "Formal", Size = "8", Color = "Brown", Price = 4599, Quantity = 19, ReorderLevel = 5, Status = "Active" }
        };

        foreach (var item in sampleItems)
        {
            if (await context.Items.CountAsync() >= 10)
            {
                break;
            }

            if (!await context.Items.AnyAsync(existing => existing.SKU == item.SKU))
            {
                item.CreatedAt = DateTime.UtcNow;
                context.Items.Add(item);
            }
        }
    }

    private static async Task SeedLocationsAsync(ApplicationDbContext context)
    {
        var locations = new[]
        {
            new StockLocation { Zone = "Marikina Warehouse", Rack = "Receiving Area", Shelf = "Sneaker Aisle", Bin = "MRK-RCV-01", Status = "Active" },
            new StockLocation { Zone = "Quezon City Warehouse", Rack = "Storage Bay 1", Shelf = "Running Shoes", Bin = "QC-STG-02", Status = "Active" },
            new StockLocation { Zone = "Makati Warehouse", Rack = "Premium Stock", Shelf = "Lifestyle Shoes", Bin = "MKT-PRM-03", Status = "Active" },
            new StockLocation { Zone = "Pasig Warehouse", Rack = "Dispatch Lane", Shelf = "Daily Orders", Bin = "PSG-DSP-04", Status = "Active" },
            new StockLocation { Zone = "Taguig Warehouse", Rack = "Bulk Storage", Shelf = "Basketball Shoes", Bin = "TGG-BLK-05", Status = "Active" },
            new StockLocation { Zone = "Paranaque Warehouse", Rack = "Import Holding", Shelf = "New Arrivals", Bin = "PRQ-IMP-06", Status = "Active" },
            new StockLocation { Zone = "Valenzuela Warehouse", Rack = "Overstock Bay", Shelf = "Casual Shoes", Bin = "VLZ-OVR-07", Status = "Active" },
            new StockLocation { Zone = "Caloocan Warehouse", Rack = "Returns Area", Shelf = "Inspection Shelf", Bin = "CLK-RTN-08", Status = "Active" },
            new StockLocation { Zone = "Mandaluyong Warehouse", Rack = "Reserve Stock", Shelf = "Formal Shoes", Bin = "MDL-RSV-09", Status = "Active" },
            new StockLocation { Zone = "Manila Warehouse", Rack = "Fast Moving Bay", Shelf = "Walking Shoes", Bin = "MNL-FST-10", Status = "Active" }
        };

        var generatedLocations = await context.StockLocations
            .Where(location =>
                location.Zone.StartsWith("Zone ") &&
                location.Rack.StartsWith("Rack ") &&
                location.Shelf.StartsWith("Shelf ") &&
                location.Bin.StartsWith("Bin "))
            .OrderBy(location => location.Id)
            .Take(locations.Length)
            .ToListAsync();

        for (var index = 0; index < generatedLocations.Count; index++)
        {
            generatedLocations[index].Zone = locations[index].Zone;
            generatedLocations[index].Rack = locations[index].Rack;
            generatedLocations[index].Shelf = locations[index].Shelf;
            generatedLocations[index].Bin = locations[index].Bin;
            generatedLocations[index].Status = locations[index].Status;
        }

        foreach (var location in locations)
        {
            if (await context.StockLocations.CountAsync() >= 10)
            {
                break;
            }

            if (!await context.StockLocations.AnyAsync(existing =>
                existing.Zone == location.Zone &&
                existing.Rack == location.Rack &&
                existing.Shelf == location.Shelf &&
                existing.Bin == location.Bin))
            {
                context.StockLocations.Add(location);
            }
        }
    }

    private static async Task EnsureLowStockAlertsAsync(ApplicationDbContext context)
    {
        if (await context.StockMovements.AnyAsync())
        {
            return;
        }

        var lowStockCount = await context.Items.CountAsync(item => item.Quantity <= item.ReorderLevel);
        if (lowStockCount >= 10)
        {
            return;
        }

        var lowStockSamples = new[]
        {
            new { SKU = "SEED-SHOE-001", Quantity = 4, ReorderLevel = 10 },
            new { SKU = "SEED-SHOE-002", Quantity = 6, ReorderLevel = 8 },
            new { SKU = "SEED-SHOE-003", Quantity = 3, ReorderLevel = 7 },
            new { SKU = "SEED-SHOE-004", Quantity = 7, ReorderLevel = 9 },
            new { SKU = "SEED-SHOE-005", Quantity = 2, ReorderLevel = 6 },
            new { SKU = "SEED-SHOE-006", Quantity = 9, ReorderLevel = 10 },
            new { SKU = "SEED-SHOE-007", Quantity = 5, ReorderLevel = 8 },
            new { SKU = "SEED-SHOE-008", Quantity = 8, ReorderLevel = 9 },
            new { SKU = "SEED-SHOE-009", Quantity = 4, ReorderLevel = 6 },
            new { SKU = "SEED-SHOE-010", Quantity = 1, ReorderLevel = 5 }
        };

        foreach (var sample in lowStockSamples)
        {
            if (await context.Items.CountAsync(item => item.Quantity <= item.ReorderLevel) >= 10)
            {
                break;
            }

            var item = await context.Items.FirstOrDefaultAsync(existing => existing.SKU == sample.SKU);
            if (item is not null)
            {
                item.Quantity = sample.Quantity;
                item.ReorderLevel = sample.ReorderLevel;
            }
        }
    }

    private static async Task SeedSuppliersAsync(ApplicationDbContext context)
    {
        var existingCount = await context.Suppliers.CountAsync();
        if (existingCount >= 10)
        {
            return;
        }

        var suppliers = new[]
        {
            new Supplier { Name = "Metro Sole Supply", ContactPerson = "Ana Santos", Phone = "0917-100-0001", Email = "ana@metrosoles.example", Address = "Quezon City", SuppliedItems = "Running and training shoes" },
            new Supplier { Name = "Prime Footwear Trading", ContactPerson = "Marco Reyes", Phone = "0917-100-0002", Email = "marco@primefootwear.example", Address = "Makati City", SuppliedItems = "Lifestyle sneakers" },
            new Supplier { Name = "NorthStep Distribution", ContactPerson = "Leo Cruz", Phone = "0917-100-0003", Email = "leo@northstep.example", Address = "Caloocan City", SuppliedItems = "Outdoor shoes" },
            new Supplier { Name = "Urban Kicks Depot", ContactPerson = "Mika Lim", Phone = "0917-100-0004", Email = "mika@urbankicks.example", Address = "Pasig City", SuppliedItems = "Casual shoes" },
            new Supplier { Name = "SportLine Partners", ContactPerson = "Carlo Dela Cruz", Phone = "0917-100-0005", Email = "carlo@sportline.example", Address = "Taguig City", SuppliedItems = "Basketball shoes" },
            new Supplier { Name = "Reliable Sole Co.", ContactPerson = "Nina Garcia", Phone = "0917-100-0006", Email = "nina@reliablesole.example", Address = "Mandaluyong City", SuppliedItems = "Formal shoes" },
            new Supplier { Name = "Pacific Shoe Hub", ContactPerson = "Jon Mercado", Phone = "0917-100-0007", Email = "jon@pacificshoe.example", Address = "Manila City", SuppliedItems = "Walking shoes" },
            new Supplier { Name = "Golden Lace Supply", ContactPerson = "Ella Tan", Phone = "0917-100-0008", Email = "ella@goldenlace.example", Address = "Paranaque City", SuppliedItems = "Canvas shoes" },
            new Supplier { Name = "ActiveStride Wholesale", ContactPerson = "Ramon Yu", Phone = "0917-100-0009", Email = "ramon@activestride.example", Address = "Las Pinas City", SuppliedItems = "Sports footwear" },
            new Supplier { Name = "EverFit Imports", ContactPerson = "Bea Aquino", Phone = "0917-100-0010", Email = "bea@everfit.example", Address = "Marikina City", SuppliedItems = "Imported shoe lines" }
        };

        foreach (var supplier in suppliers)
        {
            if (await context.Suppliers.CountAsync() >= 10)
            {
                break;
            }

            if (!await context.Suppliers.AnyAsync(existing => existing.Name == supplier.Name))
            {
                context.Suppliers.Add(supplier);
            }
        }
    }

    private static async Task SeedStockMovementsAsync(ApplicationDbContext context)
    {
        var existingCount = await context.StockMovements.CountAsync();
        if (existingCount >= 10)
        {
            return;
        }

        var items = await context.Items.OrderBy(item => item.Id).Take(10).ToListAsync();
        var suppliers = await context.Suppliers.OrderBy(supplier => supplier.Id).Take(10).ToListAsync();
        var locations = await context.StockLocations.OrderBy(location => location.Id).Take(10).ToListAsync();

        for (var index = 0; index < items.Count && await context.StockMovements.CountAsync() < 10; index++)
        {
            var reference = $"SEED-MOVE-{index + 1:000}";
            if (await context.StockMovements.AnyAsync(movement => movement.Reference == reference))
            {
                continue;
            }

            context.StockMovements.Add(new StockMovement
            {
                ItemId = items[index].Id,
                SupplierId = suppliers.Count == 0 ? null : suppliers[index % suppliers.Count].Id,
                StockLocationId = locations.Count == 0 ? null : locations[index % locations.Count].Id,
                Type = index % 3 == 0 ? "Dispatch" : "Stock In",
                Quantity = 8 + index,
                Reference = reference,
                SourceType = index % 3 == 0 ? null : "Supplier Delivery",
                DestinationRecipient = index % 3 == 0 ? $"Sample customer {index + 1}" : null,
                MovedBy = "System",
                Remarks = index % 3 == 0 ? "Sample dispatch release" : "Sample supplier receiving",
                MovementDate = DateTime.UtcNow.AddDays(-(10 - index))
            });
        }
    }

    private static async Task EnsureItemStockLocationsAsync(ApplicationDbContext context)
    {
        if (await context.ItemStockLocations.AnyAsync())
        {
            return;
        }

        var items = await context.Items
            .Where(item => item.Quantity > 0)
            .OrderBy(item => item.Id)
            .ToListAsync();
        var locations = await context.StockLocations.OrderBy(location => location.Id).ToListAsync();

        if (locations.Count == 0)
        {
            return;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var locationId = item.CurrentStockLocationId ?? locations[index % locations.Count].Id;
            item.CurrentStockLocationId = locationId;
            item.LastMovementAt ??= DateTime.UtcNow;
            item.LastMovedBy ??= "System";

            context.ItemStockLocations.Add(new ItemStockLocation
            {
                ItemId = item.Id,
                StockLocationId = locationId,
                Quantity = item.Quantity,
                UpdatedAt = DateTime.UtcNow
            });
        }
    }

    private static async Task SeedDispatchesAsync(ApplicationDbContext context)
    {
        var existingCount = await context.Dispatches.CountAsync();
        if (existingCount >= 10)
        {
            return;
        }

        var items = await context.Items.OrderBy(item => item.Id).Take(10).ToListAsync();
        var locations = await context.StockLocations.OrderBy(location => location.Id).Take(10).ToListAsync();
        var statuses = new[]
        {
            Dispatch.PendingStatus,
            Dispatch.ApprovedStatus,
            Dispatch.PickingStatus,
            Dispatch.PackingStatus,
            Dispatch.ReadyForDispatchStatus,
            Dispatch.InTransitStatus,
            Dispatch.DeliveredStatus,
            Dispatch.ReturnedStatus,
            Dispatch.CancelledStatus
        };

        for (var index = 0; index < items.Count && await context.Dispatches.CountAsync() < 10; index++)
        {
            var reference = $"SEED-ORDER-{index + 1:000}";
            if (await context.Dispatches.AnyAsync(dispatch => dispatch.CustomerReference == reference))
            {
                continue;
            }

            var status = statuses[index % statuses.Length];
            var isStockDeducted = status is Dispatch.ReadyForDispatchStatus or Dispatch.InTransitStatus or Dispatch.DeliveredStatus;

            context.Dispatches.Add(new Dispatch
            {
                CustomerReference = reference,
                TrackingNumber = $"DSP-202606{index + 1:00}-{321450 + index}",
                RecipientName = SampleRecipientNames[index % SampleRecipientNames.Length],
                RecipientContact = $"0917-200-{index + 1:0000}",
                DeliveryAddress = SampleDeliveryAddresses[index % SampleDeliveryAddresses.Length],
                ServiceType = index % 3 == 0 ? "Express Delivery" : "Standard Delivery",
                ShippingMethod = index % 3 == 0 ? "Express Shipping" : "Standard Shipping",
                PaymentMode = index % 4 == 0 ? "COD" : "Prepaid",
                CodAmount = index % 4 == 0 ? 2499 + (index * 150) : 0,
                AssignedPicker = $"Picker {(char)('A' + index % 3)}",
                AssignedPacker = $"Packer {(char)('A' + index % 3)}",
                Barcode = $"BC-SEED-{index + 1:000}",
                IsPickConfirmed = index % 2 == 0,
                PickAccuracyRate = index % 2 == 0 ? 100 : 96,
                IsPackingVerified = index % 3 != 0,
                PackageWeightKg = 1.2m + index,
                PackagingMaterials = "Standard box, tape, waybill pouch",
                PackingChecklist = "Item checked; box sealed; label printed",
                IsLabelPrinted = index % 2 == 0,
                VehicleAssignment = index % 2 == 0 ? "Van 01" : "Motorcycle 01",
                DriverAssignment = $"Driver {(char)('A' + index % 3)}",
                RoutePlan = "Metro Manila delivery route",
                DeliverySchedule = DateTime.UtcNow.AddDays(index % 3),
                DeliveryNotes = "Customer available during office hours",
                GpsLocation = "Metro Manila hub",
                CustomerNotification = "SMS notification queued",
                HasDigitalSignature = index % 4 == 0,
                PhotoProofReference = index % 4 == 0 ? $"POD-SEED-{index + 1:000}.jpg" : null,
                DispatchCost = 120 + (index * 15),
                IsStockReserved = !isStockDeducted,
                IsStockDeducted = isStockDeducted,
                LastScan = "Sample shipment loaded for monitoring",
                ItemId = items[index].Id,
                StockLocationId = locations.Count == 0 ? null : locations[index % locations.Count].Id,
                Quantity = 2 + (index % 5),
                DeliveryStatus = status,
                DispatchDate = DateTime.UtcNow.AddDays(-(9 - index)),
                EstimatedDeliveryDate = DateTime.UtcNow.AddDays(index % 3)
            });
        }
    }

    private static readonly string[] SampleRecipientNames =
    [
        "Mara Santos",
        "Jules Navarro",
        "Paolo Reyes",
        "Nina Bautista",
        "Kevin Tan"
    ];

    private static readonly string[] SampleDeliveryAddresses =
    [
        "Cubao, Quezon City",
        "Poblacion, Makati City",
        "Kapitolyo, Pasig City",
        "BGC, Taguig City",
        "San Antonio, Paranaque City"
    ];

    private static async Task SeedAdjustmentsAsync(ApplicationDbContext context)
    {
        var existingCount = await context.InventoryAdjustments.CountAsync();
        if (existingCount >= 10)
        {
            return;
        }

        var items = await context.Items.OrderBy(item => item.Id).Take(10).ToListAsync();
        var types = new[] { "Manual Correction", "Damaged Stock", "Lost Stock", "Cycle Count" };

        for (var index = 0; index < items.Count && await context.InventoryAdjustments.CountAsync() < 10; index++)
        {
            var adjustmentNumber = $"ADJ-SEED-{index + 1:000}";
            var reason = $"Sample adjustment record {index + 1:00}";
            if (await context.InventoryAdjustments.AnyAsync(adjustment =>
                adjustment.AdjustmentNumber == adjustmentNumber ||
                adjustment.Reason == reason))
            {
                continue;
            }

            context.InventoryAdjustments.Add(new InventoryAdjustment
            {
                AdjustmentNumber = adjustmentNumber,
                ItemId = items[index].Id,
                Type = types[index % types.Length],
                NewQuantity = Math.Max(0, items[index].Quantity - (index % 4)),
                Reason = reason,
                AdjustmentDate = DateTime.UtcNow.AddDays(-(8 - index))
            });
        }
    }
}
