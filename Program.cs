using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using RedondoMvcapp.Data;
using RedondoMvcapp.Security;
using RedondoMvcapp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditLogExcelExportService>();
builder.Services.AddScoped<ReportsExcelExportService>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.ManageEverything, policy =>
        policy.RequireRole(AppRoles.Admin));
    options.AddPolicy(AppPolicies.ViewInventory, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ManageInventory, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ManageLocations, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager));
    options.AddPolicy(AppPolicies.ManageAdjustments, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ApproveAdjustments, policy =>
        policy.RequireRole(AppRoles.Admin));
    options.AddPolicy(AppPolicies.ManageCycleCounts, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ApproveCycleCounts, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager));
    options.AddPolicy(AppPolicies.ViewStock, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ViewAuditLog, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff, AppRoles.Auditor));
    options.AddPolicy(AppPolicies.ProcessStock, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.InventoryStaff));
    options.AddPolicy(AppPolicies.ViewDispatch, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.DispatchStaff));
    options.AddPolicy(AppPolicies.RequestDispatch, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.DispatchStaff));
    options.AddPolicy(AppPolicies.ManageDispatch, policy =>
        policy.RequireRole(AppRoles.Admin));
    options.AddPolicy(AppPolicies.ViewReports, policy =>
        policy.RequireRole(AppRoles.Admin, AppRoles.WarehouseManager, AppRoles.DispatchStaff, AppRoles.Auditor));
});

builder.Services.AddControllersWithViews(options =>
{
    var policy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.Filters.Add(new AuthorizeFilter(policy));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

var uploadsPath = Path.Combine(app.Environment.WebRootPath, "uploads");
if (!Directory.Exists(uploadsPath))
{
    Directory.CreateDirectory(uploadsPath);
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads",
    ContentTypeProvider = new FileExtensionContentTypeProvider(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    })
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.EnsureCreated();

    if (dbContext.Database.IsSqlServer())
    {
        dbContext.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('Dispatches', 'StockLocationId') IS NULL
                ALTER TABLE [Dispatches] ADD [StockLocationId] int NULL;

            IF COL_LENGTH('Dispatches', 'TrackingNumber') IS NULL
                ALTER TABLE [Dispatches] ADD [TrackingNumber] nvarchar(40) NULL;

            IF COL_LENGTH('Dispatches', 'RecipientName') IS NULL
                ALTER TABLE [Dispatches] ADD [RecipientName] nvarchar(120) NULL;

            IF COL_LENGTH('Dispatches', 'RecipientContact') IS NULL
                ALTER TABLE [Dispatches] ADD [RecipientContact] nvarchar(30) NULL;

            IF COL_LENGTH('Dispatches', 'DeliveryAddress') IS NULL
                ALTER TABLE [Dispatches] ADD [DeliveryAddress] nvarchar(240) NULL;

            IF COL_LENGTH('Dispatches', 'ServiceType') IS NULL
                ALTER TABLE [Dispatches] ADD [ServiceType] nvarchar(40) NOT NULL CONSTRAINT DF_Dispatches_ServiceType DEFAULT 'Standard Delivery';

            IF COL_LENGTH('Dispatches', 'ShippingMethod') IS NULL
                ALTER TABLE [Dispatches] ADD [ShippingMethod] nvarchar(40) NOT NULL CONSTRAINT DF_Dispatches_ShippingMethod DEFAULT 'Standard Shipping';

            IF COL_LENGTH('Dispatches', 'PaymentMode') IS NULL
                ALTER TABLE [Dispatches] ADD [PaymentMode] nvarchar(40) NOT NULL CONSTRAINT DF_Dispatches_PaymentMode DEFAULT 'Prepaid';

            IF COL_LENGTH('Dispatches', 'CodAmount') IS NULL
                ALTER TABLE [Dispatches] ADD [CodAmount] decimal(18,2) NOT NULL CONSTRAINT DF_Dispatches_CodAmount DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'LastScan') IS NULL
                ALTER TABLE [Dispatches] ADD [LastScan] nvarchar(160) NOT NULL CONSTRAINT DF_Dispatches_LastScan DEFAULT 'Shipment awaiting scan';

            IF COL_LENGTH('Dispatches', 'EstimatedDeliveryDate') IS NULL
                ALTER TABLE [Dispatches] ADD [EstimatedDeliveryDate] datetime2 NULL;

            IF COL_LENGTH('Dispatches', 'AssignedPicker') IS NULL
                ALTER TABLE [Dispatches] ADD [AssignedPicker] nvarchar(80) NULL;

            IF COL_LENGTH('Dispatches', 'AssignedPacker') IS NULL
                ALTER TABLE [Dispatches] ADD [AssignedPacker] nvarchar(80) NULL;

            IF COL_LENGTH('Dispatches', 'Barcode') IS NULL
                ALTER TABLE [Dispatches] ADD [Barcode] nvarchar(80) NULL;

            IF COL_LENGTH('Dispatches', 'IsPickConfirmed') IS NULL
                ALTER TABLE [Dispatches] ADD [IsPickConfirmed] bit NOT NULL CONSTRAINT DF_Dispatches_IsPickConfirmed DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'PickAccuracyRate') IS NULL
                ALTER TABLE [Dispatches] ADD [PickAccuracyRate] decimal(5,2) NOT NULL CONSTRAINT DF_Dispatches_PickAccuracyRate DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'IsPackingVerified') IS NULL
                ALTER TABLE [Dispatches] ADD [IsPackingVerified] bit NOT NULL CONSTRAINT DF_Dispatches_IsPackingVerified DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'PackageWeightKg') IS NULL
                ALTER TABLE [Dispatches] ADD [PackageWeightKg] decimal(10,2) NOT NULL CONSTRAINT DF_Dispatches_PackageWeightKg DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'PackagingMaterials') IS NULL
                ALTER TABLE [Dispatches] ADD [PackagingMaterials] nvarchar(120) NULL;

            IF COL_LENGTH('Dispatches', 'PackingChecklist') IS NULL
                ALTER TABLE [Dispatches] ADD [PackingChecklist] nvarchar(240) NULL;

            IF COL_LENGTH('Dispatches', 'IsLabelPrinted') IS NULL
                ALTER TABLE [Dispatches] ADD [IsLabelPrinted] bit NOT NULL CONSTRAINT DF_Dispatches_IsLabelPrinted DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'VehicleAssignment') IS NULL
                ALTER TABLE [Dispatches] ADD [VehicleAssignment] nvarchar(80) NULL;

            IF COL_LENGTH('Dispatches', 'DriverAssignment') IS NULL
                ALTER TABLE [Dispatches] ADD [DriverAssignment] nvarchar(80) NULL;

            IF COL_LENGTH('Dispatches', 'RoutePlan') IS NULL
                ALTER TABLE [Dispatches] ADD [RoutePlan] nvarchar(160) NULL;

            IF COL_LENGTH('Dispatches', 'DeliverySchedule') IS NULL
                ALTER TABLE [Dispatches] ADD [DeliverySchedule] datetime2 NULL;

            IF COL_LENGTH('Dispatches', 'DeliveryNotes') IS NULL
                ALTER TABLE [Dispatches] ADD [DeliveryNotes] nvarchar(240) NULL;

            IF COL_LENGTH('Dispatches', 'GpsLocation') IS NULL
                ALTER TABLE [Dispatches] ADD [GpsLocation] nvarchar(120) NULL;

            IF COL_LENGTH('Dispatches', 'CustomerNotification') IS NULL
                ALTER TABLE [Dispatches] ADD [CustomerNotification] nvarchar(160) NULL;

            IF COL_LENGTH('Dispatches', 'IsDeliveryConfirmed') IS NULL
                ALTER TABLE [Dispatches] ADD [IsDeliveryConfirmed] bit NOT NULL CONSTRAINT DF_Dispatches_IsDeliveryConfirmed DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'HasDigitalSignature') IS NULL
                ALTER TABLE [Dispatches] ADD [HasDigitalSignature] bit NOT NULL CONSTRAINT DF_Dispatches_HasDigitalSignature DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'PhotoProofReference') IS NULL
                ALTER TABLE [Dispatches] ADD [PhotoProofReference] nvarchar(160) NULL;

            IF COL_LENGTH('Dispatches', 'DeliveryTimestamp') IS NULL
                ALTER TABLE [Dispatches] ADD [DeliveryTimestamp] datetime2 NULL;

            IF COL_LENGTH('Dispatches', 'CustomerConfirmation') IS NULL
                ALTER TABLE [Dispatches] ADD [CustomerConfirmation] nvarchar(120) NULL;

            IF COL_LENGTH('Dispatches', 'ReturnReason') IS NULL
                ALTER TABLE [Dispatches] ADD [ReturnReason] nvarchar(160) NULL;

            IF COL_LENGTH('Dispatches', 'HasDamagedGoods') IS NULL
                ALTER TABLE [Dispatches] ADD [HasDamagedGoods] bit NOT NULL CONSTRAINT DF_Dispatches_HasDamagedGoods DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'IsRestocked') IS NULL
                ALTER TABLE [Dispatches] ADD [IsRestocked] bit NOT NULL CONSTRAINT DF_Dispatches_IsRestocked DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'DispatchCost') IS NULL
                ALTER TABLE [Dispatches] ADD [DispatchCost] decimal(18,2) NOT NULL CONSTRAINT DF_Dispatches_DispatchCost DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'ApprovedAt') IS NULL
                ALTER TABLE [Dispatches] ADD [ApprovedAt] datetime2 NULL;

            IF COL_LENGTH('Dispatches', 'CancelledAt') IS NULL
                ALTER TABLE [Dispatches] ADD [CancelledAt] datetime2 NULL;

            IF COL_LENGTH('Dispatches', 'IsStockReserved') IS NULL
                ALTER TABLE [Dispatches] ADD [IsStockReserved] bit NOT NULL CONSTRAINT DF_Dispatches_IsStockReserved DEFAULT 0;

            IF COL_LENGTH('Dispatches', 'IsStockDeducted') IS NULL
                ALTER TABLE [Dispatches] ADD [IsStockDeducted] bit NOT NULL CONSTRAINT DF_Dispatches_IsStockDeducted DEFAULT 0;

            IF COL_LENGTH('Items', 'Barcode') IS NULL
                ALTER TABLE [Items] ADD [Barcode] nvarchar(80) NOT NULL CONSTRAINT DF_Items_Barcode DEFAULT '';

            IF COL_LENGTH('Items', 'CurrentStockLocationId') IS NULL
                ALTER TABLE [Items] ADD [CurrentStockLocationId] int NULL;

            IF COL_LENGTH('Items', 'LastMovementAt') IS NULL
                ALTER TABLE [Items] ADD [LastMovementAt] datetime2 NULL;

            IF COL_LENGTH('Items', 'LastMovedBy') IS NULL
                ALTER TABLE [Items] ADD [LastMovedBy] nvarchar(80) NULL;

            IF COL_LENGTH('StockLocations', 'Warehouse') IS NULL
                ALTER TABLE [StockLocations] ADD [Warehouse] nvarchar(50) NOT NULL CONSTRAINT DF_StockLocations_Warehouse DEFAULT 'Warehouse A';

            IF COL_LENGTH('StockLocations', 'Aisle') IS NULL
                ALTER TABLE [StockLocations] ADD [Aisle] nvarchar(50) NOT NULL CONSTRAINT DF_StockLocations_Aisle DEFAULT 'Aisle 01';

            IF COL_LENGTH('StockLocations', 'Capacity') IS NULL
                ALTER TABLE [StockLocations] ADD [Capacity] int NOT NULL CONSTRAINT DF_StockLocations_Capacity DEFAULT 100;

            IF COL_LENGTH('StockMovements', 'PreviousStockLocationId') IS NULL
                ALTER TABLE [StockMovements] ADD [PreviousStockLocationId] int NULL;

            IF COL_LENGTH('StockMovements', 'ExpectedStockLocationId') IS NULL
                ALTER TABLE [StockMovements] ADD [ExpectedStockLocationId] int NULL;

            IF COL_LENGTH('StockMovements', 'ScanCode') IS NULL
                ALTER TABLE [StockMovements] ADD [ScanCode] nvarchar(80) NULL;

            IF COL_LENGTH('StockMovements', 'MovedBy') IS NULL
                ALTER TABLE [StockMovements] ADD [MovedBy] nvarchar(80) NULL;

            IF COL_LENGTH('StockMovements', 'SourceType') IS NULL
                ALTER TABLE [StockMovements] ADD [SourceType] nvarchar(80) NULL;

            IF COL_LENGTH('StockMovements', 'DestinationRecipient') IS NULL
                ALTER TABLE [StockMovements] ADD [DestinationRecipient] nvarchar(120) NULL;

            IF COL_LENGTH('StockMovements', 'IsMisplaced') IS NULL
                ALTER TABLE [StockMovements] ADD [IsMisplaced] bit NOT NULL CONSTRAINT DF_StockMovements_IsMisplaced DEFAULT 0;

            IF COL_LENGTH('StockMovements', 'StockLocationId') IS NULL
                ALTER TABLE [StockMovements] ADD [StockLocationId] int NULL;

            IF COL_LENGTH('InventoryAdjustments', 'AdjustmentNumber') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [AdjustmentNumber] nvarchar(40) NOT NULL CONSTRAINT DF_InventoryAdjustments_AdjustmentNumber DEFAULT '';

            IF COL_LENGTH('InventoryAdjustments', 'StockLocationId') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [StockLocationId] int NULL;

            IF COL_LENGTH('InventoryAdjustments', 'SystemQuantity') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [SystemQuantity] int NOT NULL CONSTRAINT DF_InventoryAdjustments_SystemQuantity DEFAULT 0;

            IF COL_LENGTH('InventoryAdjustments', 'PhysicalQuantity') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [PhysicalQuantity] int NOT NULL CONSTRAINT DF_InventoryAdjustments_PhysicalQuantity DEFAULT 0;

            IF COL_LENGTH('InventoryAdjustments', 'AdjustmentQuantity') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [AdjustmentQuantity] int NOT NULL CONSTRAINT DF_InventoryAdjustments_AdjustmentQuantity DEFAULT 0;

            IF COL_LENGTH('InventoryAdjustments', 'Remarks') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [Remarks] nvarchar(500) NULL;

            IF COL_LENGTH('InventoryAdjustments', 'Status') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [Status] nvarchar(30) NOT NULL CONSTRAINT DF_InventoryAdjustments_Status DEFAULT 'Approved';

            IF COL_LENGTH('InventoryAdjustments', 'CreatedBy') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [CreatedBy] nvarchar(80) NULL;

            IF COL_LENGTH('InventoryAdjustments', 'ApprovedBy') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [ApprovedBy] nvarchar(80) NULL;

            IF COL_LENGTH('InventoryAdjustments', 'ApprovedAt') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [ApprovedAt] datetime2 NULL;

            IF COL_LENGTH('InventoryAdjustments', 'CreatedAt') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [CreatedAt] datetime2 NOT NULL CONSTRAINT DF_InventoryAdjustments_CreatedAt DEFAULT SYSUTCDATETIME();

            IF COL_LENGTH('InventoryAdjustments', 'UpdatedAt') IS NULL
                ALTER TABLE [InventoryAdjustments] ADD [UpdatedAt] datetime2 NOT NULL CONSTRAINT DF_InventoryAdjustments_UpdatedAt DEFAULT SYSUTCDATETIME();

            IF OBJECT_ID('InventoryAdjustmentLogs', 'U') IS NULL
                CREATE TABLE [InventoryAdjustmentLogs] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_InventoryAdjustmentLogs] PRIMARY KEY,
                    [AdjustmentId] int NOT NULL,
                    [Action] nvarchar(40) NOT NULL,
                    [OldValue] nvarchar(500) NULL,
                    [NewValue] nvarchar(500) NULL,
                    [UserId] nvarchar(80) NULL,
                    [Timestamp] datetime2 NOT NULL
                );

            IF OBJECT_ID('CycleCounts', 'U') IS NULL
                CREATE TABLE [CycleCounts] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CycleCounts] PRIMARY KEY,
                    [CountNumber] nvarchar(40) NOT NULL,
                    [Type] nvarchar(30) NOT NULL,
                    [Warehouse] nvarchar(80) NULL,
                    [StockLocationId] int NULL,
                    [ProductCategory] nvarchar(120) NULL,
                    [AssignedUsers] nvarchar(240) NULL,
                    [StartDate] datetime2 NOT NULL,
                    [DueDate] datetime2 NOT NULL,
                    [Status] nvarchar(30) NOT NULL,
                    [CreatedBy] nvarchar(80) NULL,
                    [ApprovedBy] nvarchar(80) NULL,
                    [ApprovedAt] datetime2 NULL,
                    [PostedAt] datetime2 NULL,
                    [CreatedAt] datetime2 NOT NULL,
                    [UpdatedAt] datetime2 NOT NULL
                );

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_CycleCounts_CountNumber' AND [object_id] = OBJECT_ID('CycleCounts'))
                CREATE UNIQUE INDEX [IX_CycleCounts_CountNumber] ON [CycleCounts] ([CountNumber]);

            IF OBJECT_ID('CycleCountItems', 'U') IS NULL
                CREATE TABLE [CycleCountItems] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CycleCountItems] PRIMARY KEY,
                    [CycleCountId] int NOT NULL,
                    [ItemId] int NOT NULL,
                    [StockLocationId] int NULL,
                    [SystemQuantity] int NOT NULL,
                    [PhysicalQuantity] int NULL,
                    [VarianceQuantity] int NOT NULL,
                    [VarianceCategory] nvarchar(30) NOT NULL,
                    [Status] nvarchar(30) NOT NULL,
                    [Remarks] nvarchar(300) NULL,
                    [CountedBy] nvarchar(80) NULL,
                    [CountedAt] datetime2 NULL
                );

            IF EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_CycleCountItems_CycleCountId_ItemId' AND [object_id] = OBJECT_ID('CycleCountItems'))
                DROP INDEX [IX_CycleCountItems_CycleCountId_ItemId] ON [CycleCountItems];

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_CycleCountItems_CycleCountId_ItemId_StockLocationId' AND [object_id] = OBJECT_ID('CycleCountItems'))
                CREATE UNIQUE INDEX [IX_CycleCountItems_CycleCountId_ItemId_StockLocationId] ON [CycleCountItems] ([CycleCountId], [ItemId], [StockLocationId]);

            IF OBJECT_ID('CycleCountLogs', 'U') IS NULL
                CREATE TABLE [CycleCountLogs] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CycleCountLogs] PRIMARY KEY,
                    [CycleCountId] int NOT NULL,
                    [Action] nvarchar(50) NOT NULL,
                    [OldValue] nvarchar(500) NULL,
                    [NewValue] nvarchar(500) NULL,
                    [UserId] nvarchar(80) NULL,
                    [Timestamp] datetime2 NOT NULL
                );

            IF OBJECT_ID('ItemStockLocations', 'U') IS NULL
                CREATE TABLE [ItemStockLocations] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ItemStockLocations] PRIMARY KEY,
                    [ItemId] int NOT NULL,
                    [StockLocationId] int NOT NULL,
                    [Quantity] int NOT NULL,
                    [UpdatedAt] datetime2 NOT NULL
                );

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_ItemStockLocations_ItemId_StockLocationId' AND [object_id] = OBJECT_ID('ItemStockLocations'))
                CREATE UNIQUE INDEX [IX_ItemStockLocations_ItemId_StockLocationId] ON [ItemStockLocations] ([ItemId], [StockLocationId]);

            IF OBJECT_ID('AuditLogs', 'U') IS NULL
                CREATE TABLE [AuditLogs] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AuditLogs] PRIMARY KEY,
                    [UserId] nvarchar(80) NULL,
                    [UserName] nvarchar(80) NULL,
                    [UserRole] nvarchar(80) NULL,
                    [ActionType] nvarchar(40) NOT NULL,
                    [Module] nvarchar(80) NOT NULL,
                    [RecordId] nvarchar(80) NULL,
                    [Warehouse] nvarchar(80) NULL,
                    [OldValue] nvarchar(max) NULL,
                    [NewValue] nvarchar(max) NULL,
                    [Timestamp] datetime2 NOT NULL,
                    [IpAddress] nvarchar(80) NULL,
                    [DeviceBrowser] nvarchar(512) NULL
                );

            IF COL_LENGTH('AuditLogs', 'DeviceBrowser') IS NULL
                ALTER TABLE [AuditLogs] ADD [DeviceBrowser] nvarchar(512) NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_AuditLogs_Timestamp' AND [object_id] = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_Timestamp] ON [AuditLogs] ([Timestamp]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_AuditLogs_ActionType' AND [object_id] = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_ActionType] ON [AuditLogs] ([ActionType]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_AuditLogs_Module' AND [object_id] = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_Module] ON [AuditLogs] ([Module]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_AuditLogs_UserName' AND [object_id] = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_UserName] ON [AuditLogs] ([UserName]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = 'IX_AuditLogs_Warehouse' AND [object_id] = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_Warehouse] ON [AuditLogs] ([Warehouse]);
            """);

        dbContext.Database.ExecuteSqlRaw("""
            UPDATE [Dispatches]
            SET
                [TrackingNumber] = COALESCE(REPLACE([TrackingNumber], 'LBC-', 'DSP-'), CONCAT('DSP-LEGACY-', FORMAT([Id], '000000'))),
                [RecipientName] = COALESCE([RecipientName], 'Recipient pending'),
                [RecipientContact] = COALESCE([RecipientContact], 'Contact pending'),
                [DeliveryAddress] = COALESCE([DeliveryAddress], 'Address pending'),
                [ServiceType] = CASE
                    WHEN [ServiceType] IS NULL THEN 'Standard Delivery'
                    WHEN [ServiceType] = 'LBC Regular' THEN 'Standard Delivery'
                    WHEN [ServiceType] = 'LBC Express' THEN 'Express Delivery'
                    WHEN [ServiceType] = 'LBC COP' THEN 'Customer Pickup'
                    WHEN [ServiceType] = 'LBC COD' THEN 'COD Delivery'
                    ELSE [ServiceType]
                END,
                [ShippingMethod] = COALESCE([ShippingMethod], 'Standard Shipping'),
                [PaymentMode] = COALESCE([PaymentMode], 'Prepaid'),
                [LastScan] = COALESCE([LastScan], 'Legacy dispatch ready for monitoring'),
                [EstimatedDeliveryDate] = COALESCE([EstimatedDeliveryDate], DATEADD(day, 3, [DispatchDate])),
                [Barcode] = COALESCE([Barcode], CONCAT('BC-', FORMAT([Id], '000000'))),
                [PackingChecklist] = COALESCE([PackingChecklist], 'Item checked; box sealed; label ready'),
                [CustomerNotification] = COALESCE([CustomerNotification], 'Dispatch status notification pending')
            WHERE
                [TrackingNumber] IS NULL OR
                [TrackingNumber] LIKE 'LBC-%' OR
                [RecipientName] IS NULL OR
                [RecipientContact] IS NULL OR
                [DeliveryAddress] IS NULL OR
                [ServiceType] IS NULL OR
                [ServiceType] IN ('LBC Regular', 'LBC Express', 'LBC COP', 'LBC COD') OR
                [ShippingMethod] IS NULL OR
                [PaymentMode] IS NULL OR
                [LastScan] IS NULL OR
                [EstimatedDeliveryDate] IS NULL OR
                [Barcode] IS NULL OR
                [PackingChecklist] IS NULL OR
                [CustomerNotification] IS NULL;
            """);

        dbContext.Database.ExecuteSqlRaw("""
            UPDATE [Items]
            SET [Barcode] = CASE WHEN [Barcode] IS NULL OR [Barcode] = '' THEN CONCAT('BC-ITEM-', FORMAT([Id], '000000')) ELSE [Barcode] END
            WHERE [Barcode] IS NULL OR [Barcode] = '';

            UPDATE item
            SET
                item.[CurrentStockLocationId] = latest.[StockLocationId],
                item.[LastMovementAt] = latest.[MovementDate],
                item.[LastMovedBy] = COALESCE(latest.[MovedBy], 'System')
            FROM [Items] item
            CROSS APPLY (
                SELECT TOP 1 movement.[StockLocationId], movement.[MovementDate], movement.[MovedBy]
                FROM [StockMovements] movement
                WHERE movement.[ItemId] = item.[Id] AND movement.[StockLocationId] IS NOT NULL
                ORDER BY movement.[MovementDate] DESC
            ) latest
            WHERE item.[CurrentStockLocationId] IS NULL;

            UPDATE [StockMovements]
            SET [Type] = 'Dispatch'
            WHERE [Type] = 'Stock Out';

            UPDATE [InventoryAdjustments]
            SET
                [AdjustmentNumber] = CASE WHEN [AdjustmentNumber] = '' THEN CONCAT('ADJ-LEGACY-', FORMAT([Id], '000000')) ELSE [AdjustmentNumber] END,
                [PhysicalQuantity] = CASE WHEN [PhysicalQuantity] = 0 THEN [NewQuantity] ELSE [PhysicalQuantity] END,
                [AdjustmentQuantity] = [PhysicalQuantity] - [SystemQuantity],
                [CreatedAt] = COALESCE([CreatedAt], [AdjustmentDate]),
                [UpdatedAt] = COALESCE([UpdatedAt], [AdjustmentDate])
            WHERE [AdjustmentNumber] = '' OR [PhysicalQuantity] = 0;

            INSERT INTO [ItemStockLocations] ([ItemId], [StockLocationId], [Quantity], [UpdatedAt])
            SELECT item.[Id], item.[CurrentStockLocationId], item.[Quantity], COALESCE(item.[LastMovementAt], SYSUTCDATETIME())
            FROM [Items] item
            WHERE item.[CurrentStockLocationId] IS NOT NULL
                AND item.[Quantity] > 0
                AND NOT EXISTS (
                    SELECT 1
                    FROM [ItemStockLocations] stock
                    WHERE stock.[ItemId] = item.[Id]
                        AND stock.[StockLocationId] = item.[CurrentStockLocationId]
                );
            """);

    }

    await DatabaseSeeder.SeedAsync(dbContext);
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
