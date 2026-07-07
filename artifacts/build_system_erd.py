from pathlib import Path

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "artifacts" / "system-erd"
OUT_DIR.mkdir(parents=True, exist_ok=True)
PNG_OUT = OUT_DIR / "Chupatos_Warehouse_ERP_ERD.png"
CLEAN_PNG_OUT = OUT_DIR / "Chupatos_Warehouse_ERP_ERD_Clean_Map.png"
DOCX_OUT = ROOT / "Chupatos_Warehouse_ERP_ERD.docx"


def font(size, bold=False):
    candidates = [
        Path("C:/Windows/Fonts/calibrib.ttf" if bold else "C:/Windows/Fonts/calibri.ttf"),
        Path("C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf"),
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


TITLE = font(44, True)
SUBTITLE = font(22)
ENTITY = font(25, True)
FIELD = font(18)
FIELD_BOLD = font(18, True)
REL = font(17, True)
SMALL = font(15)


ENTITIES = {
    "Items": {
        "xy": (70, 170),
        "fields": [
            "PK Id",
            "Name, SKU (UQ), Barcode",
            "Brand, Category, Size, Color",
            "Price, Quantity, ReorderLevel",
            "Status, CreatedAt",
            "FK CurrentStockLocationId",
            "LastMovementAt, LastMovedBy",
        ],
    },
    "StockLocations": {
        "xy": (770, 170),
        "fields": [
            "PK Id",
            "Warehouse, Zone",
            "Aisle, Rack, Shelf, Bin",
            "Status, Capacity",
        ],
    },
    "ItemStockLocations": {
        "xy": (420, 520),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK StockLocationId",
            "Quantity, UpdatedAt",
            "UQ ItemId + StockLocationId",
        ],
    },
    "Suppliers": {
        "xy": (1470, 170),
        "fields": [
            "PK Id",
            "Name, ContactPerson",
            "Phone, Email",
            "Address, SuppliedItems",
        ],
    },
    "StockMovements": {
        "xy": (1100, 520),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK SupplierId (nullable)",
            "FK StockLocationId (nullable)",
            "FK PreviousStockLocationId",
            "FK ExpectedStockLocationId",
            "ScanCode, MovedBy",
            "Type, Quantity, Reference",
            "Remarks, MovementDate",
            "SourceType, DestinationRecipient",
            "IsMisplaced",
        ],
    },
    "Dispatches": {
        "xy": (70, 960),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK StockLocationId (nullable)",
            "CustomerReference, TrackingNumber",
            "RecipientName, DeliveryAddress",
            "Quantity, DeliveryStatus",
            "DispatchDate, EstimatedDeliveryDate",
            "Picker/Packer, Route, Proof, Cost",
        ],
    },
    "InventoryAdjustments": {
        "xy": (770, 960),
        "fields": [
            "PK Id",
            "AdjustmentNumber (UQ)",
            "FK ItemId",
            "FK StockLocationId (nullable)",
            "Type, SystemQuantity",
            "PhysicalQuantity, AdjustmentQuantity",
            "Reason, Status",
            "CreatedBy, ApprovedBy",
        ],
    },
    "InventoryAdjustmentLogs": {
        "xy": (1470, 960),
        "fields": [
            "PK Id",
            "FK AdjustmentId",
            "Action, OldValue, NewValue",
            "UserId, Timestamp",
        ],
    },
    "CycleCounts": {
        "xy": (70, 1360),
        "fields": [
            "PK Id",
            "CountNumber (UQ)",
            "Type, Warehouse",
            "FK StockLocationId (nullable)",
            "ProductCategory, AssignedUsers",
            "StartDate, DueDate, Status",
            "CreatedBy, ApprovedBy",
        ],
    },
    "CycleCountItems": {
        "xy": (770, 1360),
        "fields": [
            "PK Id",
            "FK CycleCountId",
            "FK ItemId",
            "FK StockLocationId (nullable)",
            "SystemQuantity, PhysicalQuantity",
            "VarianceQuantity, VarianceCategory",
            "Status, CountedBy, CountedAt",
            "UQ CycleCountId + ItemId + StockLocationId",
        ],
    },
    "CycleCountLogs": {
        "xy": (1470, 1360),
        "fields": [
            "PK Id",
            "FK CycleCountId",
            "Action, OldValue, NewValue",
            "UserId, Timestamp",
        ],
    },
    "AuditLogs": {
        "xy": (1970, 960),
        "fields": [
            "PK Id",
            "UserId, UserName, UserRole",
            "ActionType, Module, RecordId",
            "Warehouse",
            "OldValue, NewValue",
            "Timestamp, IpAddress",
        ],
    },
}


RELATIONSHIPS = [
    ("Items", "ItemStockLocations", "1", "many", "item stock per location"),
    ("StockLocations", "ItemStockLocations", "1", "many", "location holds item stock"),
    ("Items", "StockMovements", "1", "many", "movement item"),
    ("Suppliers", "StockMovements", "0..1", "many", "stock-in supplier"),
    ("StockLocations", "StockMovements", "0..1", "many", "current/previous/expected loc."),
    ("Items", "Dispatches", "1", "many", "dispatched item"),
    ("StockLocations", "Dispatches", "0..1", "many", "dispatch location"),
    ("Items", "InventoryAdjustments", "1", "many", "adjusted item"),
    ("StockLocations", "InventoryAdjustments", "0..1", "many", "adjustment location"),
    ("InventoryAdjustments", "InventoryAdjustmentLogs", "1", "many", "adjustment history"),
    ("StockLocations", "CycleCounts", "0..1", "many", "count scope"),
    ("CycleCounts", "CycleCountItems", "1", "many", "count lines"),
    ("Items", "CycleCountItems", "1", "many", "counted item"),
    ("StockLocations", "CycleCountItems", "0..1", "many", "counted location"),
    ("CycleCounts", "CycleCountLogs", "1", "many", "count history"),
]


BOX_W = 520
HEADER_H = 48
LINE_H = 25
PAD = 18


def box(entity):
    x, y = ENTITIES[entity]["xy"]
    h = HEADER_H + PAD + len(ENTITIES[entity]["fields"]) * LINE_H + PAD
    return (x, y, x + BOX_W, y + h)


def center(entity):
    x1, y1, x2, y2 = box(entity)
    return ((x1 + x2) // 2, (y1 + y2) // 2)


def edge_point(entity, target):
    x1, y1, x2, y2 = box(entity)
    cx, cy = center(entity)
    tx, ty = center(target)
    if abs(tx - cx) > abs(ty - cy):
        return (x2 if tx > cx else x1, cy)
    return (cx, y2 if ty > cy else y1)


def draw_table(draw, name, data):
    x, y = data["xy"]
    fields = data["fields"]
    h = HEADER_H + PAD + len(fields) * LINE_H + PAD
    draw.rounded_rectangle((x, y, x + BOX_W, y + h), radius=18, fill="#ffffff", outline="#b7c5d8", width=2)
    draw.rounded_rectangle((x, y, x + BOX_W, y + HEADER_H), radius=18, fill="#0b2545", outline="#0b2545")
    draw.rectangle((x, y + HEADER_H - 15, x + BOX_W, y + HEADER_H), fill="#0b2545")
    draw.text((x + PAD, y + 11), name, font=ENTITY, fill="#ffffff")
    fy = y + HEADER_H + PAD - 4
    for field in fields:
        f = FIELD_BOLD if field.startswith("PK") or field.startswith("FK") or "(UQ)" in field or field.startswith("UQ") else FIELD
        color = "#0f172a" if f == FIELD_BOLD else "#334155"
        draw.text((x + PAD, fy), field, font=f, fill=color)
        fy += LINE_H


def draw_arrow_label(draw, p1, p2, label):
    x1, y1 = p1
    x2, y2 = p2
    mx, my = (x1 + x2) // 2, (y1 + y2) // 2
    # Orthogonal elbow line.
    if abs(x2 - x1) > abs(y2 - y1):
        mid = ((x1 + x2) // 2, y1)
        points = [p1, mid, (mid[0], y2), p2]
    else:
        mid = (x1, (y1 + y2) // 2)
        points = [p1, mid, (x2, mid[1]), p2]
    draw.line(points, fill="#64748b", width=3)
    r = 5
    draw.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill="#0b2545")
    draw.polygon([(x2, y2), (x2 - 10, y2 - 7), (x2 - 10, y2 + 7)], fill="#64748b") if x2 > x1 else draw.polygon([(x2, y2), (x2 + 10, y2 - 7), (x2 + 10, y2 + 7)], fill="#64748b")
    tw = draw.textbbox((0, 0), label, font=SMALL)[2]
    draw.rounded_rectangle((mx - tw // 2 - 8, my - 16, mx + tw // 2 + 8, my + 14), radius=8, fill="#f8fafc", outline="#d8e0ea")
    draw.text((mx - tw // 2, my - 11), label, font=SMALL, fill="#475569")


def build_png():
    img = Image.new("RGB", (2560, 1900), "#f4f7fb")
    draw = ImageDraw.Draw(img)
    draw.rectangle((0, 0, 2560, 115), fill="#0f172a")
    draw.text((70, 28), "Chupatos Warehouse ERP System - Entity Relationship Diagram", font=TITLE, fill="#f8fafc")
    draw.text((72, 82), "Generated from ASP.NET Core models and ApplicationDbContext relationships", font=SUBTITLE, fill="#cbd5e1")

    for left, right, lcard, rcard, label in RELATIONSHIPS:
        p1 = edge_point(left, right)
        p2 = edge_point(right, left)
        draw_arrow_label(draw, p1, p2, f"{lcard} to {rcard}: {label}")

    for name, data in ENTITIES.items():
        draw_table(draw, name, data)

    legend_x, legend_y = 1970, 170
    draw.rounded_rectangle((legend_x, legend_y, legend_x + 500, legend_y + 250), radius=18, fill="#ffffff", outline="#b7c5d8", width=2)
    draw.text((legend_x + 24, legend_y + 20), "Legend", font=ENTITY, fill="#0b2545")
    legend = [
        "PK = Primary Key",
        "FK = Foreign Key",
        "UQ = Unique constraint",
        "1 to many = parent record has many child records",
        "0..1 = optional relationship",
        "AuditLogs is standalone tracking data",
    ]
    ly = legend_y + 62
    for item in legend:
        draw.text((legend_x + 28, ly), item, font=FIELD, fill="#334155")
        ly += 28

    img.save(PNG_OUT)
    print(PNG_OUT)


def build_clean_map():
    img = Image.new("RGB", (2200, 1550), "#f8fafc")
    draw = ImageDraw.Draw(img)
    draw.rectangle((0, 0, 2200, 120), fill="#0f172a")
    draw.text((60, 28), "Chupatos Warehouse ERP System - Clean ERD Relationship Map", font=TITLE, fill="#f8fafc")
    draw.text((62, 82), "Module-grouped view of tables, keys, and main relationships", font=SUBTITLE, fill="#cbd5e1")

    groups = [
        ("Core Inventory", 70, 170, "#e0f2fe", [
            ("Items", "PK Id | SKU unique | current location FK"),
            ("StockLocations", "PK Id | warehouse/place/capacity"),
            ("ItemStockLocations", "PK Id | FK ItemId | FK StockLocationId | quantity"),
            ("Suppliers", "PK Id | supplier contact data"),
            ("StockMovements", "PK Id | FK ItemId | FK SupplierId | FK location ids"),
        ]),
        ("Outbound Dispatch", 70, 790, "#ffedd5", [
            ("Dispatches", "PK Id | FK ItemId | FK StockLocationId | status/route/proof"),
        ]),
        ("Inventory Adjustment", 780, 790, "#fef9c3", [
            ("InventoryAdjustments", "PK Id | adjustment number unique | FK item/location"),
            ("InventoryAdjustmentLogs", "PK Id | FK AdjustmentId | old/new values"),
        ]),
        ("Cycle Count", 1490, 790, "#dcfce7", [
            ("CycleCounts", "PK Id | count number unique | FK StockLocationId"),
            ("CycleCountItems", "PK Id | FK CycleCountId | FK ItemId | FK StockLocationId"),
            ("CycleCountLogs", "PK Id | FK CycleCountId | old/new values"),
        ]),
        ("Audit Trail", 780, 1220, "#ede9fe", [
            ("AuditLogs", "PK Id | user/action/module/record/warehouse/timestamp"),
        ]),
    ]

    entity_centers = {}
    for title, x, y, fill, rows in groups:
        width = 640
        height = 78 + len(rows) * 82
        draw.rounded_rectangle((x, y, x + width, y + height), radius=18, fill=fill, outline="#cbd5e1", width=2)
        draw.text((x + 24, y + 18), title, font=ENTITY, fill="#0b2545")
        row_y = y + 70
        for name, detail in rows:
            draw.rounded_rectangle((x + 22, row_y, x + width - 22, row_y + 62), radius=12, fill="#ffffff", outline="#d8e0ea")
            draw.text((x + 42, row_y + 9), name, font=FIELD_BOLD, fill="#0f172a")
            draw.text((x + 42, row_y + 34), detail, font=SMALL, fill="#475569")
            entity_centers[name] = (x + width // 2, row_y + 31)
            row_y += 82

    relationship_lines = [
        "Items 1 - many ItemStockLocations",
        "StockLocations 1 - many ItemStockLocations",
        "Items 1 - many StockMovements",
        "Suppliers 0..1 - many StockMovements",
        "StockLocations 0..1 - many StockMovements",
        "Items 1 - many Dispatches",
        "StockLocations 0..1 - many Dispatches",
        "Items 1 - many InventoryAdjustments",
        "StockLocations 0..1 - many InventoryAdjustments",
        "InventoryAdjustments 1 - many InventoryAdjustmentLogs",
        "StockLocations 0..1 - many CycleCounts",
        "CycleCounts 1 - many CycleCountItems",
        "Items 1 - many CycleCountItems",
        "StockLocations 0..1 - many CycleCountItems",
        "CycleCounts 1 - many CycleCountLogs",
        "AuditLogs stores standalone user action history",
    ]

    x, y = 1490, 170
    draw.rounded_rectangle((x, y, x + 640, y + 560), radius=18, fill="#ffffff", outline="#cbd5e1", width=2)
    draw.text((x + 24, y + 18), "Relationship Summary", font=ENTITY, fill="#0b2545")
    ly = y + 68
    for item in relationship_lines:
        draw.text((x + 30, ly), "- " + item, font=SMALL, fill="#334155")
        ly += 29

    draw.rounded_rectangle((70, 1320, 710, 1460), radius=18, fill="#ffffff", outline="#cbd5e1", width=2)
    draw.text((95, 1345), "Legend", font=ENTITY, fill="#0b2545")
    for i, item in enumerate(["PK = Primary Key", "FK = Foreign Key", "UQ = Unique constraint", "0..1 = optional parent relationship"], 0):
        draw.text((100, 1390 + i * 25), item, font=SMALL, fill="#334155")

    img.save(CLEAN_PNG_OUT)
    print(CLEAN_PNG_OUT)


def build_docx():
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Inches(0.7)
    section.bottom_margin = Inches(0.7)
    section.left_margin = Inches(0.7)
    section.right_margin = Inches(0.7)

    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = title.add_run("Chupatos Warehouse ERP System - ERD")
    run.bold = True
    run.font.size = Pt(18)
    run.font.color.rgb = RGBColor(11, 37, 69)

    desc = doc.add_paragraph(
        "This ERD is based on the system's ASP.NET Core model classes and ApplicationDbContext configuration. "
        "It shows inventory, warehouse location, stock movement, dispatch, adjustment, cycle count, and audit log entities."
    )
    desc.alignment = WD_ALIGN_PARAGRAPH.CENTER

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(str(PNG_OUT), width=Inches(7.0))

    doc.add_page_break()
    clean_title = doc.add_paragraph()
    clean_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    clean_run = clean_title.add_run("Clean ERD Relationship Map")
    clean_run.bold = True
    clean_run.font.size = Pt(16)
    clean_run.font.color.rgb = RGBColor(11, 37, 69)

    clean_desc = doc.add_paragraph(
        "This second view groups the same entities by module and lists the major relationships in a simpler layout."
    )
    clean_desc.alignment = WD_ALIGN_PARAGRAPH.CENTER

    clean_p = doc.add_paragraph()
    clean_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    clean_p.add_run().add_picture(str(CLEAN_PNG_OUT), width=Inches(7.0))

    doc.save(DOCX_OUT)
    print(DOCX_OUT)


def main():
    build_png()
    build_clean_map()
    build_docx()


if __name__ == "__main__":
    main()
