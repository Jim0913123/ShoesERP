from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "artifacts" / "normalized-erd-pictures"
OUT_DIR.mkdir(parents=True, exist_ok=True)

FULL_OUT = OUT_DIR / "Warehouse_ERP_Normalized_ERD_Full.png"
CLEAN_OUT = OUT_DIR / "Warehouse_ERP_Normalized_ERD_Clean.png"


def font(size, bold=False):
    candidates = [
        Path("C:/Windows/Fonts/calibrib.ttf" if bold else "C:/Windows/Fonts/calibri.ttf"),
        Path("C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf"),
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


TITLE = font(48, True)
SUBTITLE = font(24)
ENTITY = font(26, True)
FIELD = font(18)
FIELD_BOLD = font(18, True)
SMALL = font(16)
REL = font(15, True)


ENTITIES = {
    "Roles": {
        "xy": (80, 170),
        "fields": ["PK RoleId", "RoleName (UQ)", "Description", "CreatedAt"],
    },
    "Users": {
        "xy": (600, 170),
        "fields": ["PK UserId", "FK RoleId", "Username (UQ)", "PasswordHash", "FullName, Email", "AssignedWarehouse", "IsActive, LastLoginAt", "CreatedAt"],
    },
    "Categories": {
        "xy": (1120, 170),
        "fields": ["PK CategoryId", "CategoryName (UQ)", "Description", "IsActive"],
    },
    "Suppliers": {
        "xy": (1640, 170),
        "fields": ["PK SupplierId", "SupplierName", "ContactPerson", "Phone, Email", "Address", "IsActive, CreatedAt"],
    },
    "Products": {
        "xy": (1120, 520),
        "fields": ["PK ProductId", "FK CategoryId", "FK SupplierId", "ProductName, Brand", "Description", "BasePrice", "ReorderLevel", "Status, CreatedAt"],
    },
    "ProductVariants": {
        "xy": (1120, 890),
        "fields": ["PK VariantId", "FK ProductId", "SKU (UQ)", "Barcode (UQ)", "Size, Color", "UnitPrice", "Status, CreatedAt"],
    },
    "WarehouseLocations": {
        "xy": (1640, 890),
        "fields": ["PK LocationId", "WarehouseName", "Zone, Aisle", "Rack, Shelf, Bin", "Capacity", "Status"],
    },
    "Inventory": {
        "xy": (1380, 1240),
        "fields": ["PK InventoryId", "FK VariantId", "FK LocationId", "QuantityOnHand", "QuantityReserved", "LastUpdatedAt", "UQ VariantId + LocationId"],
    },
    "StockIns": {
        "xy": (80, 650),
        "fields": ["PK StockInId", "FK SupplierId", "FK ReceivedByUserId", "ReferenceNo (UQ)", "StockInDate", "Remarks", "Status"],
    },
    "StockInDetails": {
        "xy": (80, 1010),
        "fields": ["PK StockInDetailId", "FK StockInId", "FK VariantId", "FK LocationId", "Quantity", "UnitCost"],
    },
    "StockOuts": {
        "xy": (600, 650),
        "fields": ["PK StockOutId", "FK ProcessedByUserId", "ReferenceNo (UQ)", "StockOutDate", "Reason", "Remarks", "Status"],
    },
    "StockOutDetails": {
        "xy": (600, 1010),
        "fields": ["PK StockOutDetailId", "FK StockOutId", "FK VariantId", "FK LocationId", "Quantity"],
    },
    "Dispatches": {
        "xy": (80, 1410),
        "fields": ["PK DispatchId", "FK CreatedByUserId", "FK ApprovedByUserId", "CustomerReference", "TrackingNumber (UQ)", "Recipient / Address", "DeliveryStatus", "DispatchDate", "EstimatedDeliveryDate"],
    },
    "DispatchDetails": {
        "xy": (600, 1410),
        "fields": ["PK DispatchDetailId", "FK DispatchId", "FK VariantId", "FK LocationId", "Quantity", "PickedQuantity", "PackedQuantity"],
    },
    "InventoryAdjustments": {
        "xy": (1120, 1590),
        "fields": ["PK AdjustmentId", "FK CreatedByUserId", "FK ApprovedByUserId", "AdjustmentNo (UQ)", "AdjustmentType", "Reason", "Status", "CreatedAt, ApprovedAt"],
    },
    "AdjustmentDetails": {
        "xy": (1640, 1590),
        "fields": ["PK AdjustmentDetailId", "FK AdjustmentId", "FK VariantId", "FK LocationId", "SystemQuantity", "PhysicalQuantity", "AdjustmentQuantity", "Remarks"],
    },
    "Reports": {
        "xy": (80, 1870),
        "fields": ["PK ReportId", "FK GeneratedByUserId", "ReportType", "DateFrom, DateTo", "GeneratedAt", "FilePath"],
    },
    "AuditLogs": {
        "xy": (600, 1870),
        "fields": ["PK AuditLogId", "FK UserId", "ActionType", "ModuleName", "RecordId", "OldValue, NewValue", "IpAddress", "CreatedAt"],
    },
}


RELATIONSHIPS = [
    ("Roles", "Users", "1", "M", "role users"),
    ("Users", "StockIns", "1", "M", "receives"),
    ("Users", "StockOuts", "1", "M", "processes"),
    ("Users", "Dispatches", "1", "M", "creates/approves"),
    ("Users", "InventoryAdjustments", "1", "M", "creates/approves"),
    ("Users", "Reports", "1", "M", "generates"),
    ("Users", "AuditLogs", "1", "M", "performs"),
    ("Categories", "Products", "1", "M", "classifies"),
    ("Suppliers", "Products", "1", "M", "supplies"),
    ("Products", "ProductVariants", "1", "M", "has variants"),
    ("ProductVariants", "Inventory", "1", "M", "stored quantity"),
    ("WarehouseLocations", "Inventory", "1", "M", "stores"),
    ("Suppliers", "StockIns", "1", "M", "stock source"),
    ("StockIns", "StockInDetails", "1", "M", "contains"),
    ("ProductVariants", "StockInDetails", "1", "M", "received"),
    ("WarehouseLocations", "StockInDetails", "1", "M", "received at"),
    ("StockOuts", "StockOutDetails", "1", "M", "contains"),
    ("ProductVariants", "StockOutDetails", "1", "M", "removed"),
    ("WarehouseLocations", "StockOutDetails", "1", "M", "removed from"),
    ("Dispatches", "DispatchDetails", "1", "M", "contains"),
    ("ProductVariants", "DispatchDetails", "1", "M", "dispatch item"),
    ("WarehouseLocations", "DispatchDetails", "1", "M", "picked from"),
    ("InventoryAdjustments", "AdjustmentDetails", "1", "M", "contains"),
    ("ProductVariants", "AdjustmentDetails", "1", "M", "adjusted"),
    ("WarehouseLocations", "AdjustmentDetails", "1", "M", "adjusted at"),
]


BOX_W = 430
HEADER_H = 48
LINE_H = 24
PAD = 16


def table_box(name):
    x, y = ENTITIES[name]["xy"]
    h = HEADER_H + PAD + len(ENTITIES[name]["fields"]) * LINE_H + PAD
    return x, y, x + BOX_W, y + h


def center(name):
    x1, y1, x2, y2 = table_box(name)
    return (x1 + x2) // 2, (y1 + y2) // 2


def edge_point(name, other):
    x1, y1, x2, y2 = table_box(name)
    cx, cy = center(name)
    ox, oy = center(other)
    if abs(ox - cx) > abs(oy - cy):
        return (x2 if ox > cx else x1, cy)
    return (cx, y2 if oy > cy else y1)


def draw_entity(draw, name, data):
    x, y = data["xy"]
    h = HEADER_H + PAD + len(data["fields"]) * LINE_H + PAD
    draw.rounded_rectangle((x, y, x + BOX_W, y + h), radius=16, fill="#ffffff", outline="#b7c5d8", width=2)
    draw.rounded_rectangle((x, y, x + BOX_W, y + HEADER_H), radius=16, fill="#0b2545", outline="#0b2545")
    draw.rectangle((x, y + HEADER_H - 12, x + BOX_W, y + HEADER_H), fill="#0b2545")
    draw.text((x + PAD, y + 10), name, font=ENTITY, fill="#ffffff")
    yy = y + HEADER_H + PAD - 4
    for field in data["fields"]:
        is_key = field.startswith("PK") or field.startswith("FK") or "(UQ)" in field or field.startswith("UQ")
        draw.text((x + PAD, yy), field, font=FIELD_BOLD if is_key else FIELD, fill="#0f172a" if is_key else "#475569")
        yy += LINE_H


def draw_relationship(draw, a, b, left_card, right_card, label):
    p1 = edge_point(a, b)
    p2 = edge_point(b, a)
    x1, y1 = p1
    x2, y2 = p2
    # Light elbow lines behind boxes.
    if abs(x2 - x1) > abs(y2 - y1):
        midx = (x1 + x2) // 2
        points = [(x1, y1), (midx, y1), (midx, y2), (x2, y2)]
    else:
        midy = (y1 + y2) // 2
        points = [(x1, y1), (x1, midy), (x2, midy), (x2, y2)]
    draw.line(points, fill="#7b8aa0", width=2)
    draw.ellipse((x1 - 4, y1 - 4, x1 + 4, y1 + 4), fill="#0b2545")
    draw.ellipse((x2 - 4, y2 - 4, x2 + 4, y2 + 4), fill="#0b2545")
    mx, my = (x1 + x2) // 2, (y1 + y2) // 2
    short = f"{left_card}:{right_card}"
    tw = draw.textbbox((0, 0), short, font=REL)[2]
    draw.rounded_rectangle((mx - tw // 2 - 8, my - 14, mx + tw // 2 + 8, my + 12), radius=7, fill="#f8fafc", outline="#d8e0ea")
    draw.text((mx - tw // 2, my - 10), short, font=REL, fill="#475569")


def build_full():
    img = Image.new("RGB", (2220, 2260), "#f4f7fb")
    draw = ImageDraw.Draw(img)
    draw.rectangle((0, 0, 2220, 120), fill="#0f172a")
    draw.text((60, 26), "Warehouse ERP System - Complete Normalized ERD", font=TITLE, fill="#f8fafc")
    draw.text((62, 82), "Shoes-only e-commerce warehouse database with PK, FK, variants, inventory, dispatch, reports, and audit logs", font=SUBTITLE, fill="#cbd5e1")

    for rel in RELATIONSHIPS:
        draw_relationship(draw, *rel)
    for name, data in ENTITIES.items():
        draw_entity(draw, name, data)

    lx, ly = 1640, 2020
    draw.rounded_rectangle((lx, ly, lx + 480, ly + 170), radius=16, fill="#ffffff", outline="#b7c5d8", width=2)
    draw.text((lx + 24, ly + 18), "Legend", font=ENTITY, fill="#0b2545")
    for i, item in enumerate(["PK = Primary Key", "FK = Foreign Key", "UQ = Unique constraint", "1:M = One-to-many relationship"], 0):
        draw.text((lx + 28, ly + 62 + i * 26), item, font=FIELD, fill="#334155")

    img.save(FULL_OUT)
    print(FULL_OUT)


def clean_group(draw, title, x, y, w, rows, fill):
    row_h = 64
    h = 78 + row_h * len(rows)
    draw.rounded_rectangle((x, y, x + w, y + h), radius=18, fill=fill, outline="#cbd5e1", width=2)
    draw.text((x + 24, y + 18), title, font=ENTITY, fill="#0b2545")
    yy = y + 68
    for name, detail in rows:
        draw.rounded_rectangle((x + 22, yy, x + w - 22, yy + 48), radius=11, fill="#ffffff", outline="#d8e0ea")
        draw.text((x + 42, yy + 7), name, font=FIELD_BOLD, fill="#0f172a")
        draw.text((x + 220, yy + 9), detail, font=SMALL, fill="#475569")
        yy += row_h


def build_clean():
    img = Image.new("RGB", (1900, 1450), "#f8fafc")
    draw = ImageDraw.Draw(img)
    draw.rectangle((0, 0, 1900, 110), fill="#0f172a")
    draw.text((55, 24), "Warehouse ERP System - Clean ERD Picture", font=TITLE, fill="#f8fafc")
    draw.text((57, 78), "Normalized module-grouped view for documentation and presentation", font=SUBTITLE, fill="#cbd5e1")

    clean_group(draw, "Access Control", 70, 160, 760, [
        ("Roles", "role master list"),
        ("Users", "FK RoleId; user account and warehouse scope"),
    ], "#e0f2fe")

    clean_group(draw, "Product Catalog", 970, 160, 760, [
        ("Categories", "shoe categories"),
        ("Suppliers", "supplier master data"),
        ("Products", "FK CategoryId; FK SupplierId"),
        ("ProductVariants", "FK ProductId; SKU; barcode; size; color"),
    ], "#dcfce7")

    clean_group(draw, "Warehouse Inventory", 70, 520, 760, [
        ("WarehouseLocations", "warehouse / zone / aisle / rack / shelf / bin"),
        ("Inventory", "FK VariantId; FK LocationId; on-hand and reserved stock"),
    ], "#fef9c3")

    clean_group(draw, "Stock Transactions", 970, 560, 760, [
        ("StockIns", "FK SupplierId; FK ReceivedByUserId"),
        ("StockInDetails", "FK StockInId; FK VariantId; FK LocationId"),
        ("StockOuts", "FK ProcessedByUserId"),
        ("StockOutDetails", "FK StockOutId; FK VariantId; FK LocationId"),
    ], "#ffedd5")

    clean_group(draw, "Dispatch and Adjustments", 70, 880, 760, [
        ("Dispatches", "FK CreatedByUserId; FK ApprovedByUserId"),
        ("DispatchDetails", "FK DispatchId; FK VariantId; FK LocationId"),
        ("InventoryAdjustments", "FK CreatedByUserId; FK ApprovedByUserId"),
        ("AdjustmentDetails", "FK AdjustmentId; FK VariantId; FK LocationId"),
    ], "#ede9fe")

    clean_group(draw, "Reports and Audit", 970, 920, 760, [
        ("Reports", "FK GeneratedByUserId"),
        ("AuditLogs", "FK UserId; action and change history"),
    ], "#fce7f3")

    summary = [
        "Roles 1:M Users",
        "Categories 1:M Products",
        "Suppliers 1:M Products and StockIns",
        "Products 1:M ProductVariants",
        "ProductVariants + WarehouseLocations M:N through Inventory",
        "StockIns, StockOuts, Dispatches, and Adjustments use detail rows",
        "Users generate transactions, reports, and audit logs",
    ]
    sx, sy = 70, 1245
    draw.rounded_rectangle((sx, sy, sx + 1660, sy + 150), radius=18, fill="#ffffff", outline="#cbd5e1", width=2)
    draw.text((sx + 24, sy + 18), "Relationship Summary", font=ENTITY, fill="#0b2545")
    x = sx + 30
    y = sy + 62
    for i, text in enumerate(summary):
        draw.text((x, y), "- " + text, font=SMALL, fill="#334155")
        y += 24
        if i == 3:
            x = sx + 780
            y = sy + 62

    img.save(CLEAN_OUT)
    print(CLEAN_OUT)


def main():
    build_full()
    build_clean()


if __name__ == "__main__":
    main()
