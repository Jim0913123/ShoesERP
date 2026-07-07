from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "CleanERD.png"

W, H = 2600, 1800
BG = "white"
INK = "black"
HEADER = (245, 245, 245)


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    candidates = [
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
        "C:/Windows/Fonts/calibrib.ttf" if bold else "C:/Windows/Fonts/calibri.ttf",
    ]
    for path in candidates:
        if Path(path).exists():
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


TITLE_FONT = font(38, True)
NOTE_FONT = font(20)
TABLE_FONT = font(22, True)
FIELD_FONT = font(18)
FIELD_BOLD = font(18, True)
REL_FONT = font(16)


BOX_W = 390
HEADER_H = 44
ROW_H = 27
PAD = 14


entities = {
    "ITEMS": {
        "xy": (90, 160),
        "fields": [
            "PK Id",
            "UK SKU",
            "Name",
            "Brand",
            "Category",
            "Quantity",
            "ReorderLevel",
            "FK CurrentStockLocationId",
        ],
    },
    "ITEM_STOCK_LOCATIONS": {
        "xy": (585, 160),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK StockLocationId",
            "Quantity",
            "UpdatedAt",
        ],
    },
    "STOCK_LOCATIONS": {
        "xy": (1080, 160),
        "fields": [
            "PK Id",
            "Warehouse",
            "Zone",
            "Aisle",
            "Rack",
            "Shelf",
            "Bin",
            "Capacity",
            "Status",
        ],
    },
    "SUPPLIERS": {
        "xy": (1575, 160),
        "fields": [
            "PK Id",
            "Name",
            "ContactPerson",
            "Phone",
            "Email",
            "SuppliedItems",
        ],
    },
    "STOCK_MOVEMENTS": {
        "xy": (1575, 555),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK SupplierId",
            "FK StockLocationId",
            "Type",
            "Quantity",
            "Reference",
            "MovementDate",
        ],
    },
    "DISPATCHES": {
        "xy": (90, 610),
        "fields": [
            "PK Id",
            "CustomerReference",
            "TrackingNumber",
            "FK ItemId",
            "FK StockLocationId",
            "Quantity",
            "DeliveryStatus",
            "DispatchDate",
        ],
    },
    "INVENTORY_ADJUSTMENTS": {
        "xy": (585, 610),
        "fields": [
            "PK Id",
            "UK AdjustmentNumber",
            "FK ItemId",
            "FK StockLocationId",
            "SystemQuantity",
            "PhysicalQuantity",
            "Status",
            "AdjustmentDate",
        ],
    },
    "INVENTORY_ADJUSTMENT_LOGS": {
        "xy": (1080, 610),
        "fields": [
            "PK Id",
            "FK AdjustmentId",
            "Action",
            "OldValue",
            "NewValue",
            "UserId",
            "Timestamp",
        ],
    },
    "CYCLE_COUNTS": {
        "xy": (90, 1110),
        "fields": [
            "PK Id",
            "UK CountNumber",
            "Type",
            "FK StockLocationId",
            "Status",
            "StartDate",
            "DueDate",
        ],
    },
    "CYCLE_COUNT_ITEMS": {
        "xy": (585, 1110),
        "fields": [
            "PK Id",
            "FK CycleCountId",
            "FK ItemId",
            "FK StockLocationId",
            "SystemQuantity",
            "PhysicalQuantity",
            "VarianceQuantity",
            "Status",
        ],
    },
    "CYCLE_COUNT_LOGS": {
        "xy": (1080, 1110),
        "fields": [
            "PK Id",
            "FK CycleCountId",
            "Action",
            "OldValue",
            "NewValue",
            "UserId",
            "Timestamp",
        ],
    },
}


def rect(name: str) -> tuple[int, int, int, int]:
    x, y = entities[name]["xy"]
    h = HEADER_H + PAD + len(entities[name]["fields"]) * ROW_H + PAD
    return x, y, x + BOX_W, y + h


def anchor(name: str, side: str, offset: int = 0) -> tuple[int, int]:
    x1, y1, x2, y2 = rect(name)
    if side == "left":
        return x1, (y1 + y2) // 2 + offset
    if side == "right":
        return x2, (y1 + y2) // 2 + offset
    if side == "top":
        return (x1 + x2) // 2 + offset, y1
    if side == "bottom":
        return (x1 + x2) // 2 + offset, y2
    raise ValueError(side)


def draw_entity(draw: ImageDraw.ImageDraw, name: str) -> None:
    x1, y1, x2, y2 = rect(name)
    draw.rounded_rectangle((x1, y1, x2, y2), radius=8, fill=BG, outline=INK, width=3)
    draw.rounded_rectangle((x1, y1, x2, y1 + HEADER_H), radius=8, fill=HEADER, outline=INK, width=3)
    draw.line((x1, y1 + HEADER_H, x2, y1 + HEADER_H), fill=INK, width=3)
    draw.text((x1 + PAD, y1 + 10), name, fill=INK, font=TABLE_FONT)

    y = y1 + HEADER_H + PAD
    for field in entities[name]["fields"]:
        f = FIELD_BOLD if field.startswith(("PK", "FK", "UK")) else FIELD_FONT
        draw.text((x1 + PAD, y), field, fill=INK, font=f)
        y += ROW_H


def draw_line(draw: ImageDraw.ImageDraw, start: tuple[int, int], end: tuple[int, int], label: str = "") -> None:
    sx, sy = start
    ex, ey = end
    draw.line((sx, sy, ex, ey), fill=INK, width=2)

    # Simple crow-foot at child side.
    dx = ex - sx
    dy = ey - sy
    length = max((dx * dx + dy * dy) ** 0.5, 1)
    ux = dx / length
    uy = dy / length
    px = -uy
    py = ux
    size = 12
    child = (ex, ey)
    base = (ex - ux * size, ey - uy * size)
    draw.line((child[0], child[1], base[0] + px * size, base[1] + py * size), fill=INK, width=2)
    draw.line((child[0], child[1], base[0] - px * size, base[1] - py * size), fill=INK, width=2)

    if label:
        mx = (sx + ex) / 2
        my = (sy + ey) / 2
        tw = draw.textlength(label, font=REL_FONT)
        draw.rectangle((mx - tw / 2 - 4, my - 13, mx + tw / 2 + 4, my + 8), fill=BG)
        draw.text((mx - tw / 2, my - 12), label, fill=INK, font=REL_FONT)


def main() -> None:
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)

    draw.text((90, 48), "Clean ERD - Warehouse ERP Shoes Inventory System", fill=INK, font=TITLE_FONT)
    draw.text((90, 96), "Simplified project documentation version. PK = Primary Key, FK = Foreign Key, UK = Unique Key.", fill=INK, font=NOTE_FONT)

    relationships = [
        ("ITEMS", "right", "ITEM_STOCK_LOCATIONS", "left", "1:M"),
        ("STOCK_LOCATIONS", "left", "ITEM_STOCK_LOCATIONS", "right", "1:M"),
        ("SUPPLIERS", "bottom", "STOCK_MOVEMENTS", "top", "1:M"),
        ("ITEMS", "right", "STOCK_MOVEMENTS", "left", "1:M"),
        ("STOCK_LOCATIONS", "right", "STOCK_MOVEMENTS", "left", "1:M"),
        ("ITEMS", "bottom", "DISPATCHES", "top", "1:M"),
        ("STOCK_LOCATIONS", "bottom", "DISPATCHES", "top", "1:M"),
        ("ITEMS", "bottom", "INVENTORY_ADJUSTMENTS", "top", "1:M"),
        ("STOCK_LOCATIONS", "bottom", "INVENTORY_ADJUSTMENTS", "top", "1:M"),
        ("INVENTORY_ADJUSTMENTS", "right", "INVENTORY_ADJUSTMENT_LOGS", "left", "1:M"),
        ("STOCK_LOCATIONS", "bottom", "CYCLE_COUNTS", "top", "1:M"),
        ("CYCLE_COUNTS", "right", "CYCLE_COUNT_ITEMS", "left", "1:M"),
        ("ITEMS", "bottom", "CYCLE_COUNT_ITEMS", "top", "1:M"),
        ("STOCK_LOCATIONS", "bottom", "CYCLE_COUNT_ITEMS", "top", "1:M"),
        ("CYCLE_COUNTS", "right", "CYCLE_COUNT_LOGS", "left", "1:M"),
    ]

    # Draw relationships first so boxes stay visually dominant.
    for parent, pside, child, cside, label in relationships:
        draw_line(draw, anchor(parent, pside), anchor(child, cside), label)

    for name in entities:
        draw_entity(draw, name)

    note = "Note: Users/Roles are in-memory in AccountController; no persisted Users table exists in the current codebase."
    draw.text((90, 1690), note, fill=INK, font=NOTE_FONT)

    img.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
