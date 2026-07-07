from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "UseCaseDiagram.png"

W, H = 2400, 2300
BG = "white"
INK = "black"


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
SUBTITLE_FONT = font(24)
LABEL_FONT = font(20, True)
USECASE_FONT = font(22, True)
LEGEND_FONT = font(18)


actors = {
    "Super Admin": (170, 270),
    "Warehouse\nManager": (170, 720),
    "Inventory\nStaff": (170, 1230),
    "Auditor": (2200, 820),
    "Dispatch\nStaff": (2200, 1910),
}

use_cases = {
    "Manage Users": (1180, 250),
    "Manage Roles": (1180, 360),
    "Configure Settings": (1180, 470),
    "Access All Modules": (1180, 580),
    "Manage Inventory": (1180, 760),
    "Manage Locations": (1180, 870),
    "Approve Adjustments": (1180, 980),
    "Monitor Dispatch": (1180, 1090),
    "View Reports": (1180, 1200),
    "Add / Update Items": (1180, 1340),
    "Process Stock In": (1180, 1460),
    "Process Stock Out": (1180, 1580),
    "Manage Dispatch Orders": (1180, 1740),
    "Update Delivery Status": (1180, 1850),
    "Print Dispatch Reports": (1180, 1960),
    "View Audit Logs": (1900, 980),
    "Read-Only Access": (1900, 1090),
}

ELLIPSE_W = 560
ELLIPSE_H = 84


connections = [
    ("Super Admin", "Manage Users"),
    ("Super Admin", "Manage Roles"),
    ("Super Admin", "Configure Settings"),
    ("Super Admin", "Access All Modules"),
    ("Warehouse\nManager", "Manage Inventory"),
    ("Warehouse\nManager", "Manage Locations"),
    ("Warehouse\nManager", "Approve Adjustments"),
    ("Warehouse\nManager", "Monitor Dispatch"),
    ("Warehouse\nManager", "View Reports"),
    ("Inventory\nStaff", "Add / Update Items"),
    ("Inventory\nStaff", "Process Stock In"),
    ("Inventory\nStaff", "Process Stock Out"),
    ("Auditor", "View Audit Logs"),
    ("Auditor", "Read-Only Access"),
    ("Auditor", "View Reports"),
    ("Dispatch\nStaff", "Manage Dispatch Orders"),
    ("Dispatch\nStaff", "Update Delivery Status"),
    ("Dispatch\nStaff", "Print Dispatch Reports"),
]


shared_connections = [
    ("Super Admin", "View Reports"),
]


def draw_actor(draw: ImageDraw.ImageDraw, label: str, center: tuple[int, int]) -> None:
    x, y = center
    head_r = 36
    draw.ellipse((x - head_r, y - 105, x + head_r, y - 33), outline=INK, width=4)
    draw.line((x, y - 33, x, y + 75), fill=INK, width=4)
    draw.line((x - 60, y + 8, x + 60, y + 8), fill=INK, width=4)
    draw.line((x, y + 75, x - 48, y + 145), fill=INK, width=4)
    draw.line((x, y + 75, x + 48, y + 145), fill=INK, width=4)

    lines = label.split("\n")
    total_h = len(lines) * 24
    ty = y + 162
    for line in lines:
        tw = draw.textlength(line, font=LABEL_FONT)
        draw.text((x - tw / 2, ty), line, fill=INK, font=LABEL_FONT)
        ty += 25


def draw_use_case(draw: ImageDraw.ImageDraw, label: str, center: tuple[int, int], dashed: bool = False) -> None:
    x, y = center
    rect = (x - ELLIPSE_W // 2, y - ELLIPSE_H // 2, x + ELLIPSE_W // 2, y + ELLIPSE_H // 2)
    if dashed:
        draw_dashed_ellipse(draw, rect, width=3)
    else:
        draw.ellipse(rect, outline=INK, width=4)
    tw = draw.textlength(label, font=USECASE_FONT)
    draw.text((x - tw / 2, y - 14), label, fill=INK, font=USECASE_FONT)


def draw_dashed_ellipse(draw: ImageDraw.ImageDraw, rect: tuple[int, int, int, int], width: int = 3) -> None:
    x1, y1, x2, y2 = rect
    # Approximate dashed ellipse with short arc segments.
    for start in range(0, 360, 18):
        draw.arc(rect, start=start, end=start + 10, fill=INK, width=width)


def use_case_edge(label: str, actor_label: str) -> tuple[int, int]:
    x, y = use_cases[label]
    if actors[actor_label][0] < x:
        return x - ELLIPSE_W // 2, y
    return x + ELLIPSE_W // 2, y


def actor_edge(label: str, target_label: str) -> tuple[int, int]:
    x, y = actors[label]
    tx, _ = use_cases[target_label]
    if x < tx:
        return x + 76, y - 20
    return x - 76, y - 20


def draw_connection(draw: ImageDraw.ImageDraw, actor: str, use_case: str, dashed: bool = False) -> None:
    start = actor_edge(actor, use_case)
    end = use_case_edge(use_case, actor)
    if dashed:
        draw_dashed_line(draw, start, end, width=2)
    else:
        draw.line((start[0], start[1], end[0], end[1]), fill=INK, width=2)


def draw_dashed_line(draw: ImageDraw.ImageDraw, start: tuple[int, int], end: tuple[int, int], width: int = 2) -> None:
    x1, y1 = start
    x2, y2 = end
    dx = x2 - x1
    dy = y2 - y1
    length = (dx * dx + dy * dy) ** 0.5
    if length == 0:
        return
    dash = 16
    gap = 10
    step = dash + gap
    t = 0
    while t < length:
        t2 = min(t + dash, length)
        sx = x1 + dx * (t / length)
        sy = y1 + dy * (t / length)
        ex = x1 + dx * (t2 / length)
        ey = y1 + dy * (t2 / length)
        draw.line((sx, sy, ex, ey), fill=INK, width=width)
        t += step


def draw_system_boundary(draw: ImageDraw.ImageDraw) -> None:
    rect = (430, 130, 2030, 2145)
    draw.rounded_rectangle(rect, radius=34, outline=INK, width=3)
    # Cover bits of the solid line with white to create a dashed-looking boundary.
    x1, y1, x2, y2 = rect
    for x in range(x1 + 20, x2 - 20, 44):
        draw.line((x, y1, x + 22, y1), fill=BG, width=5)
        draw.line((x, y2, x + 22, y2), fill=BG, width=5)
    for y in range(y1 + 20, y2 - 20, 44):
        draw.line((x1, y, x1, y + 22), fill=BG, width=5)
        draw.line((x2, y, x2, y + 22), fill=BG, width=5)

    subtitle = "Chupatos Warehouse Inventory System"
    tw = draw.textlength(subtitle, font=SUBTITLE_FONT)
    draw.text(((x1 + x2) / 2 - tw / 2, y1 + 22), subtitle, fill=(80, 80, 80), font=SUBTITLE_FONT)


def draw_legend(draw: ImageDraw.ImageDraw) -> None:
    x, y = 650, 2210
    draw.rounded_rectangle((x, y, x + 1120, y + 48), radius=8, outline=(180, 180, 180), width=2)
    items = [
        ("Super Admin", False),
        ("Warehouse Mgr", False),
        ("Shared", True),
        ("Inventory Staff", False),
        ("Dispatch Staff", False),
        ("Auditor", True),
    ]
    cx = x + 34
    for label, dashed in items:
        if dashed:
            draw_dashed_ellipse(draw, (cx, y + 10, cx + 72, y + 38), width=2)
        else:
            draw.ellipse((cx, y + 10, cx + 72, y + 38), outline=INK, width=3)
        draw.text((cx + 86, y + 13), label, fill=INK, font=LEGEND_FONT)
        cx += 180
    draw_dashed_line(draw, (cx, y + 25), (cx + 62, y + 25), width=2)
    draw.text((cx + 75, y + 13), "= shared/inherited", fill=INK, font=LEGEND_FONT)


def main() -> None:
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)

    title = "Warehouse ERP - Role-Based Access Use Case Diagram"
    tw = draw.textlength(title, font=TITLE_FONT)
    draw.text((W / 2 - tw / 2, 28), title, fill=INK, font=TITLE_FONT)

    draw_system_boundary(draw)

    for actor, center in actors.items():
        draw_actor(draw, actor, center)

    dashed_use_cases = {"View Reports", "Read-Only Access"}
    for label, center in use_cases.items():
        draw_use_case(draw, label, center, dashed=label in dashed_use_cases)

    for actor, use_case in connections:
        draw_connection(draw, actor, use_case)

    for actor, use_case in shared_connections:
        draw_connection(draw, actor, use_case, dashed=True)

    draw_legend(draw)
    img.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
