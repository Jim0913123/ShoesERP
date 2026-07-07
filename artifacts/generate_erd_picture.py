from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "ERD.png"

W, H = 2400, 1800
BG = "white"
INK = "black"
GRAY = (245, 245, 245)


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
SUBTITLE_FONT = font(21)
TABLE_FONT = font(22, True)
FIELD_FONT = font(17)
FIELD_BOLD = font(17, True)
REL_FONT = font(15)


entities = {
    "ITEMS": {
        "xy": (90, 150),
        "fields": [
            "PK Id",
            "UK SKU",
            "Name",
            "Barcode",
            "Brand",
            "Category",
            "Size",
            "Color",
            "Price",
            "Quantity",
            "ReorderLevel",
            "Status",
            "FK CurrentStockLocationId",
        ],
    },
    "STOCK_LOCATIONS": {
        "xy": (780, 150),
        "fields": [
            "PK Id",
            "Warehouse",
            "Zone",
            "Aisle",
            "Rack",
            "Shelf",
            "Bin",
            "Status",
            "Capacity",
        ],
    },
    "ITEM_STOCK_LOCATIONS": {
        "xy": (430, 520),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK StockLocationId",
            "Quantity",
            "UpdatedAt",
        ],
    },
    "SUPPLIERS": {
        "xy": (1470, 150),
        "fields": [
            "PK Id",
            "Name",
            "ContactPerson",
            "Phone",
            "Email",
            "Address",
            "SuppliedItems",
        ],
    },
    "STOCK_MOVEMENTS": {
        "xy": (1360, 520),
        "fields": [
            "PK Id",
            "FK ItemId",
            "FK SupplierId",
            "FK StockLocationId",
            "FK PreviousStockLocationId",
            "FK ExpectedStockLocationId",
            "Type",
            "Quantity",
            "Reference",
            "MovementDate",
            "IsMisplaced",
        ],
    },
    "DISPATCHES": {
        "xy": (90, 940),
        "fields": [
            "PK Id",
            "CustomerReference",
            "TrackingNumber",
            "RecipientName",
            "FK ItemId",
            "FK StockLocationId",
            "Quantity",
            "DeliveryStatus",
            "DispatchDate",
            "IsStockReserved",
            "IsStockDeducted",
        ],
    },
    "INVENTORY_ADJUSTMENTS": {
        "xy": (780, 940),
        "fields": [
            "PK Id",
            "UK AdjustmentNumber",
            "FK ItemId",
            "FK StockLocationId",
            "Type",
            "SystemQuantity",
            "PhysicalQuantity",
            "AdjustmentQuantity",
            "Status",
            "AdjustmentDate",
        ],
    },
    "INVENTORY_ADJUSTMENT_LOGS": {
        "xy": (1500, 990),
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
        "xy": (90, 1360),
        "fields": [
            "PK Id",
            "UK CountNumber",
            "Type",
            "FK StockLocationId",
            "ProductCategory",
            "AssignedUsers",
            "Status",
            "StartDate",
            "DueDate",
        ],
    },
    "CYCLE_COUNT_ITEMS": {
        "xy": (780, 1360),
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
        "xy": (1500, 1380),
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


BOX_W = 430
HEADER_H = 44
ROW_H = 25
PAD = 14


def box_rect(name: str) -> tuple[int, int, int, int]:
    x, y = entities[name]["xy"]
    h = HEADER_H + PAD + len(entities[name]["fields"]) * ROW_H + PAD
    return x, y, x + BOX_W, y + h


def draw_entity(draw: ImageDraw.ImageDraw, name: str) -> None:
    x1, y1, x2, y2 = box_rect(name)
    draw.rounded_rectangle((x1, y1, x2, y2), radius=8, fill=BG, outline=INK, width=3)
    draw.rounded_rectangle((x1, y1, x2, y1 + HEADER_H), radius=8, fill=GRAY, outline=INK, width=3)
    draw.line((x1, y1 + HEADER_H, x2, y1 + HEADER_H), fill=INK, width=3)
    draw.text((x1 + PAD, y1 + 10), name, fill=INK, font=TABLE_FONT)

    y = y1 + HEADER_H + PAD
    for field in entities[name]["fields"]:
        use_font = FIELD_BOLD if field.startswith(("PK", "FK", "UK")) else FIELD_FONT
        draw.text((x1 + PAD, y), field, fill=INK, font=use_font)
        y += ROW_H


def point(name: str, side: str) -> tuple[int, int]:
    x1, y1, x2, y2 = box_rect(name)
    mid_y = (y1 + y2) // 2
    mid_x = (x1 + x2) // 2
    if side == "left":
        return x1, mid_y
    if side == "right":
        return x2, mid_y
    if side == "top":
        return mid_x, y1
    if side == "bottom":
        return mid_x, y2
    raise ValueError(side)


def draw_arrow(draw: ImageDraw.ImageDraw, start: tuple[int, int], end: tuple[int, int], label: str, offset: int = 0) -> None:
    sx, sy = start
    ex, ey = end
    mx = (sx + ex) / 2
    my = (sy + ey) / 2 + offset
    draw.line((sx, sy, ex, ey), fill=INK, width=2)

    # Crow's foot style at the child end.
    size = 11
    direction = -1 if ex > sx else 1
    draw.line((ex, ey, ex + direction * size, ey - size), fill=INK, width=2)
    draw.line((ex, ey, ex + direction * size, ey + size), fill=INK, width=2)
    draw.line((ex, ey - size, ex, ey + size), fill=INK, width=2)

    if label:
        tw = draw.textlength(label, font=REL_FONT)
        tx = mx - tw / 2
        ty = my - 17
        draw.rectangle((tx - 5, ty - 2, tx + tw + 5, ty + 20), fill=BG)
        draw.text((tx, ty), label, fill=INK, font=REL_FONT)


def main() -> None:
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)

    draw.text((90, 48), "Redondo MVC Warehouse Inventory Management System - ERD", fill=INK, font=TITLE_FONT)
    draw.text((90, 96), "White background, black text. PK = Primary Key, FK = Foreign Key, UK = Unique Key.", fill=INK, font=SUBTITLE_FONT)

    relationships = [
        ("ITEMS", "right", "ITEM_STOCK_LOCATIONS", "left", "1 to many"),
        ("STOCK_LOCATIONS", "bottom", "ITEM_STOCK_LOCATIONS", "top", "1 to many"),
        ("ITEMS", "right", "STOCK_MOVEMENTS", "left", "1 to many"),
        ("SUPPLIERS", "bottom", "STOCK_MOVEMENTS", "top", "1 to many"),
        ("STOCK_LOCATIONS", "right", "STOCK_MOVEMENTS", "left", "1 to many"),
        ("ITEMS", "bottom", "DISPATCHES", "top", "1 to many"),
        ("STOCK_LOCATIONS", "left", "DISPATCHES", "top", "1 to many"),
        ("ITEMS", "bottom", "INVENTORY_ADJUSTMENTS", "left", "1 to many"),
        ("STOCK_LOCATIONS", "bottom", "INVENTORY_ADJUSTMENTS", "top", "1 to many"),
        ("INVENTORY_ADJUSTMENTS", "right", "INVENTORY_ADJUSTMENT_LOGS", "left", "1 to many"),
        ("STOCK_LOCATIONS", "left", "CYCLE_COUNTS", "top", "1 to many"),
        ("CYCLE_COUNTS", "right", "CYCLE_COUNT_ITEMS", "left", "1 to many"),
        ("ITEMS", "bottom", "CYCLE_COUNT_ITEMS", "top", "1 to many"),
        ("STOCK_LOCATIONS", "bottom", "CYCLE_COUNT_ITEMS", "top", "1 to many"),
        ("CYCLE_COUNTS", "right", "CYCLE_COUNT_LOGS", "left", "1 to many"),
    ]

    for index, (parent, parent_side, child, child_side, label) in enumerate(relationships):
        draw_arrow(draw, point(parent, parent_side), point(child, child_side), label, offset=(index % 3 - 1) * 14)

    for name in entities:
        draw_entity(draw, name)

    img.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
