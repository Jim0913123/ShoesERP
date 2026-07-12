using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Data;

public class ApplicationDbContext : DbContext
{
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private bool _savingAuditLogs;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor? httpContextAccessor = null)
        : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemStockLocation> ItemStockLocations => Set<ItemStockLocation>();
    public DbSet<StockLocation> StockLocations => Set<StockLocation>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Dispatch> Dispatches => Set<Dispatch>();
    public DbSet<InventoryAdjustment> InventoryAdjustments => Set<InventoryAdjustment>();
    public DbSet<InventoryAdjustmentLog> InventoryAdjustmentLogs => Set<InventoryAdjustmentLog>();
    public DbSet<CycleCount> CycleCounts => Set<CycleCount>();
    public DbSet<CycleCountItem> CycleCountItems => Set<CycleCountItem>();
    public DbSet<CycleCountLog> CycleCountLogs => Set<CycleCountLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasIndex(item => item.SKU).IsUnique();

            entity.Property(item => item.Name).HasMaxLength(120);
            entity.Property(item => item.SKU).HasMaxLength(40);
            entity.Property(item => item.Barcode).HasMaxLength(80);
            entity.Property(item => item.Brand).HasMaxLength(80);
            entity.Property(item => item.Category).HasMaxLength(80);
            entity.Property(item => item.Size).HasMaxLength(30);
            entity.Property(item => item.Color).HasMaxLength(40);
            entity.Property(item => item.Status).HasMaxLength(30);
            entity.Property(item => item.Price).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ItemStockLocation>(entity =>
        {
            entity.HasIndex(stock => new { stock.ItemId, stock.StockLocationId }).IsUnique();
            entity.HasOne(stock => stock.Item)
                .WithMany()
                .HasForeignKey(stock => stock.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(stock => stock.StockLocation)
                .WithMany()
                .HasForeignKey(stock => stock.StockLocationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StockLocation>(entity =>
        {
            entity.Property(location => location.Warehouse).HasMaxLength(50);
            entity.Property(location => location.Zone).HasMaxLength(50);
            entity.Property(location => location.Aisle).HasMaxLength(50);
            entity.Property(location => location.Rack).HasMaxLength(50);
            entity.Property(location => location.Shelf).HasMaxLength(50);
            entity.Property(location => location.Bin).HasMaxLength(50);
            entity.Property(location => location.Status).HasMaxLength(30);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.Property(movement => movement.ScanCode).HasMaxLength(80);
            entity.Property(movement => movement.MovedBy).HasMaxLength(80);
            entity.Property(movement => movement.SourceType).HasMaxLength(80);
            entity.Property(movement => movement.DestinationRecipient).HasMaxLength(120);
            entity.HasOne(movement => movement.PreviousStockLocation)
                .WithMany()
                .HasForeignKey(movement => movement.PreviousStockLocationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(movement => movement.ExpectedStockLocation)
                .WithMany()
                .HasForeignKey(movement => movement.ExpectedStockLocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Dispatch>(entity =>
        {
            entity.Property(dispatch => dispatch.CustomerReference).HasMaxLength(120);
            entity.Property(dispatch => dispatch.TrackingNumber).HasMaxLength(40);
            entity.Property(dispatch => dispatch.RecipientName).HasMaxLength(120);
            entity.Property(dispatch => dispatch.RecipientContact).HasMaxLength(30);
            entity.Property(dispatch => dispatch.DeliveryAddress).HasMaxLength(240);
            entity.Property(dispatch => dispatch.ServiceType).HasMaxLength(40);
            entity.Property(dispatch => dispatch.ShippingMethod).HasMaxLength(40);
            entity.Property(dispatch => dispatch.PaymentMode).HasMaxLength(40);
            entity.Property(dispatch => dispatch.CodAmount).HasPrecision(18, 2);
            entity.Property(dispatch => dispatch.LastScan).HasMaxLength(160);
            entity.Property(dispatch => dispatch.AssignedPicker).HasMaxLength(80);
            entity.Property(dispatch => dispatch.AssignedPacker).HasMaxLength(80);
            entity.Property(dispatch => dispatch.Barcode).HasMaxLength(80);
            entity.Property(dispatch => dispatch.PickAccuracyRate).HasPrecision(5, 2);
            entity.Property(dispatch => dispatch.PackageWeightKg).HasPrecision(10, 2);
            entity.Property(dispatch => dispatch.PackagingMaterials).HasMaxLength(120);
            entity.Property(dispatch => dispatch.PackingChecklist).HasMaxLength(240);
            entity.Property(dispatch => dispatch.VehicleAssignment).HasMaxLength(80);
            entity.Property(dispatch => dispatch.DriverAssignment).HasMaxLength(80);
            entity.Property(dispatch => dispatch.RoutePlan).HasMaxLength(160);
            entity.Property(dispatch => dispatch.DeliveryNotes).HasMaxLength(240);
            entity.Property(dispatch => dispatch.GpsLocation).HasMaxLength(120);
            entity.Property(dispatch => dispatch.CustomerNotification).HasMaxLength(160);
            entity.Property(dispatch => dispatch.PhotoProofReference).HasMaxLength(160);
            entity.Property(dispatch => dispatch.CustomerConfirmation).HasMaxLength(120);
            entity.Property(dispatch => dispatch.ReturnReason).HasMaxLength(160);
            entity.Property(dispatch => dispatch.DispatchCost).HasPrecision(18, 2);
            entity.Property(dispatch => dispatch.DeliveryStatus).HasMaxLength(40);
        });

        modelBuilder.Entity<InventoryAdjustment>(entity =>
        {
            entity.Property(adjustment => adjustment.AdjustmentNumber).HasMaxLength(40);
            entity.HasIndex(adjustment => adjustment.AdjustmentNumber).IsUnique();
            entity.Property(adjustment => adjustment.Type).HasMaxLength(40);
            entity.Property(adjustment => adjustment.Reason).HasMaxLength(200);
            entity.Property(adjustment => adjustment.Remarks).HasMaxLength(500);
            entity.Property(adjustment => adjustment.Status).HasMaxLength(30);
            entity.Property(adjustment => adjustment.CreatedBy).HasMaxLength(80);
            entity.Property(adjustment => adjustment.ApprovedBy).HasMaxLength(80);
        });

        modelBuilder.Entity<InventoryAdjustmentLog>(entity =>
        {
            entity.Property(log => log.Action).HasMaxLength(40);
            entity.Property(log => log.OldValue).HasMaxLength(500);
            entity.Property(log => log.NewValue).HasMaxLength(500);
            entity.Property(log => log.UserId).HasMaxLength(80);
            entity.HasOne(log => log.Adjustment)
                .WithMany()
                .HasForeignKey(log => log.AdjustmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CycleCount>(entity =>
        {
            entity.Property(count => count.CountNumber).HasMaxLength(40);
            entity.HasIndex(count => count.CountNumber).IsUnique();
            entity.Property(count => count.Type).HasMaxLength(30);
            entity.Property(count => count.Warehouse).HasMaxLength(80);
            entity.Property(count => count.ProductCategory).HasMaxLength(120);
            entity.Property(count => count.AssignedUsers).HasMaxLength(240);
            entity.Property(count => count.Status).HasMaxLength(30);
            entity.Property(count => count.CreatedBy).HasMaxLength(80);
            entity.Property(count => count.ApprovedBy).HasMaxLength(80);
        });

        modelBuilder.Entity<CycleCountItem>(entity =>
        {
            entity.HasIndex(item => new { item.CycleCountId, item.ItemId, item.StockLocationId }).IsUnique();
            entity.Property(item => item.VarianceCategory).HasMaxLength(30);
            entity.Property(item => item.Status).HasMaxLength(30);
            entity.Property(item => item.Remarks).HasMaxLength(300);
            entity.Property(item => item.CountedBy).HasMaxLength(80);
        });

        modelBuilder.Entity<CycleCountLog>(entity =>
        {
            entity.Property(log => log.Action).HasMaxLength(50);
            entity.Property(log => log.OldValue).HasMaxLength(500);
            entity.Property(log => log.NewValue).HasMaxLength(500);
            entity.Property(log => log.UserId).HasMaxLength(80);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(log => log.UserId).HasMaxLength(80);
            entity.Property(log => log.UserName).HasMaxLength(80);
            entity.Property(log => log.UserRole).HasMaxLength(80);
            entity.Property(log => log.ActionType).HasMaxLength(40);
            entity.Property(log => log.Module).HasMaxLength(80);
            entity.Property(log => log.RecordId).HasMaxLength(80);
            entity.Property(log => log.Warehouse).HasMaxLength(80);
            entity.Property(log => log.IpAddress).HasMaxLength(80);
            entity.Property(log => log.DeviceBrowser).HasMaxLength(512);
            entity.HasIndex(log => log.Timestamp);
            entity.HasIndex(log => log.ActionType);
            entity.HasIndex(log => log.Module);
            entity.HasIndex(log => log.UserName);
            entity.HasIndex(log => log.Warehouse);
        });

    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_savingAuditLogs || !ShouldAuditCurrentRequest())
        {
            return await base.SaveChangesAsync(cancellationToken);
        }

        var auditEntries = await BuildAuditLogsAsync(cancellationToken);
        var result = await base.SaveChangesAsync(cancellationToken);

        if (auditEntries.Count > 0)
        {
            foreach (var auditEntry in auditEntries)
            {
                auditEntry.Log.RecordId ??= GetPrimaryKeyValue(auditEntry.Entry)?.ToString();
                AuditLogs.Add(auditEntry.Log);
            }

            _savingAuditLogs = true;
            try
            {
                await base.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                _savingAuditLogs = false;
            }
        }

        return result;
    }

    private bool ShouldAuditCurrentRequest()
    {
        var user = _httpContextAccessor?.HttpContext?.User;
        return user?.Identity?.IsAuthenticated == true;
    }

    private async Task<List<PendingAuditLog>> BuildAuditLogsAsync(CancellationToken cancellationToken)
    {
        ChangeTracker.DetectChanges();

        var auditLogs = new List<PendingAuditLog>();
        var user = _httpContextAccessor?.HttpContext?.User;
        var userName = user?.Identity?.Name ?? "System";
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? userName;
        var userRole = user?.FindFirstValue(ClaimTypes.Role) ?? "System";
        var ipAddress = _httpContextAccessor?.HttpContext?.Connection.RemoteIpAddress?.ToString();
        var deviceBrowser = _httpContextAccessor?.HttpContext?.Request.Headers.UserAgent.ToString();
        var assignedWarehouse = WarehouseAccess.GetAssignedWarehouse(user ?? new ClaimsPrincipal()) ?? "All Warehouses";

        foreach (var entry in ChangeTracker.Entries()
            .Where(entry => entry.Entity is not AuditLog &&
                entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            var module = GetModuleName(entry.Entity);
            if (module is null)
            {
                continue;
            }

            var oldValues = entry.State == EntityState.Added
                ? null
                : await GetOldValuesAsync(entry, cancellationToken);
            var newValues = entry.State == EntityState.Deleted
                ? null
                : GetCurrentValues(entry);

            if (entry.State == EntityState.Modified && oldValues is not null && newValues is not null &&
                JsonSerializer.Serialize(oldValues) == JsonSerializer.Serialize(newValues))
            {
                continue;
            }

            auditLogs.Add(new PendingAuditLog(
                entry,
                new AuditLog
                {
                    UserId = userId,
                    UserName = userName,
                    UserRole = userRole,
                    ActionType = GetActionType(entry),
                    Module = module,
                    RecordId = entry.State == EntityState.Added ? null : GetPrimaryKeyValue(entry)?.ToString(),
                    Warehouse = GetWarehouse(entry.Entity) ?? assignedWarehouse,
                    OldValue = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
                    NewValue = newValues is null ? null : JsonSerializer.Serialize(newValues),
                    Timestamp = DateTime.UtcNow,
                    IpAddress = ipAddress,
                    DeviceBrowser = deviceBrowser
                }));
        }

        return auditLogs;
    }

    private async Task<Dictionary<string, object?>?> GetOldValuesAsync(EntityEntry entry, CancellationToken cancellationToken)
    {
        var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);
        if (databaseValues is null)
        {
            return null;
        }

        return databaseValues.Properties
            .Where(property => !property.IsPrimaryKey())
            .ToDictionary(property => property.Name, property => databaseValues[property]);
    }

    private static Dictionary<string, object?> GetCurrentValues(EntityEntry entry)
    {
        return entry.Properties
            .Where(property => !property.Metadata.IsPrimaryKey())
            .ToDictionary(property => property.Metadata.Name, property => property.CurrentValue);
    }

    private static object? GetPrimaryKeyValue(EntityEntry entry)
    {
        var primaryKey = entry.Metadata.FindPrimaryKey();
        var keyProperty = primaryKey?.Properties.FirstOrDefault();
        return keyProperty is null ? null : entry.Property(keyProperty.Name).CurrentValue;
    }

    private static string GetActionType(EntityEntry entry)
    {
        return entry.Entity switch
        {
            Dispatch => "Dispatch",
            StockMovement movement when !string.IsNullOrWhiteSpace(movement.Type) => movement.Type,
            StockMovement => "Update",
            InventoryAdjustment => "Adjustment",
            _ => entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                EntityState.Deleted => "Delete",
                _ => "Update"
            }
        };
    }

    private static string? GetModuleName(object entity)
    {
        return entity switch
        {
            Item => "Items",
            ItemStockLocation => "Inventory",
            Dispatch => "Dispatch",
            Supplier => "Supplier",
            StockLocation => "Stock Location",
            StockMovement => "Inventory",
            InventoryAdjustment => "Inventory",
            CycleCount or CycleCountItem => "Inventory",
            _ => null
        };
    }

    private static string? GetWarehouse(object entity)
    {
        return entity switch
        {
            StockLocation location => location.Warehouse,
            CycleCount count => count.Warehouse ?? count.StockLocation?.Warehouse,
            Dispatch dispatch => dispatch.StockLocation?.Warehouse,
            StockMovement movement => movement.StockLocation?.Warehouse,
            InventoryAdjustment adjustment => adjustment.StockLocation?.Warehouse,
            ItemStockLocation stock => stock.StockLocation?.Warehouse,
            CycleCountItem item => item.StockLocation?.Warehouse,
            _ => null
        };
    }

    private sealed record PendingAuditLog(EntityEntry Entry, AuditLog Log);
}
