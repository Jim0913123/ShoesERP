from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "artifacts" / "code-screenshots"
OUT_DIR.mkdir(parents=True, exist_ok=True)


SNIPPETS = [
    {
        "name": "dashboard-controller-code.png",
        "title": "Dashboard Source Code - HomeController.Index",
        "file": ROOT / "Controllers" / "HomeController.cs",
        "start": 19,
        "end": 149,
    },
    {
        "name": "reports-controller-code.png",
        "title": "Reports Source Code - ReportsController.Index",
        "file": ROOT / "Controllers" / "ReportsController.cs",
        "start": 19,
        "end": 72,
    },
    {
        "name": "locations-controller-code.png",
        "title": "Location Management Source Code - LocationsController",
        "file": ROOT / "Controllers" / "LocationsController.cs",
        "start": 19,
        "end": 93,
    },
    {
        "name": "pagination-algorithm-code.png",
        "title": "Pagination Algorithm - PaginatedList<T>",
        "file": ROOT / "Models" / "PaginatedList.cs",
        "start": 1,
        "end": 35,
    },
]


def load_font(size: int):
    candidates = [
        Path("C:/Windows/Fonts/consola.ttf"),
        Path("C:/Windows/Fonts/cour.ttf"),
        Path("C:/Windows/Fonts/lucon.ttf"),
    ]
    for candidate in candidates:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def draw_code_screenshot(snippet):
    font = load_font(18)
    title_font = load_font(22)
    small_font = load_font(14)

    lines = snippet["file"].read_text(encoding="utf-8").splitlines()
    selected = [
        f"{line_no:4}: {lines[line_no - 1]}"
        for line_no in range(snippet["start"], min(snippet["end"], len(lines)) + 1)
    ]

    line_height = 25
    padding_x = 28
    padding_y = 24
    header_height = 76
    max_width = max(
        ImageDraw.Draw(Image.new("RGB", (1, 1))).textbbox((0, 0), line, font=font)[2]
        for line in selected
    )
    width = min(max(max_width + padding_x * 2, 1200), 1900)
    height = header_height + (len(selected) * line_height) + padding_y

    image = Image.new("RGB", (width, height), "#0f172a")
    draw = ImageDraw.Draw(image)
    draw.rectangle([(0, 0), (width, header_height)], fill="#111827")
    draw.text((padding_x, 14), snippet["title"], font=title_font, fill="#f8fafc")
    draw.text(
        (padding_x, 45),
        str(snippet["file"].relative_to(ROOT)).replace("\\", "/"),
        font=small_font,
        fill="#94a3b8",
    )

    y = header_height + 12
    for raw_line in selected:
        line_no, _, code = raw_line.partition(": ")
        draw.text((padding_x, y), f"{line_no}:", font=font, fill="#64748b")
        draw.text((padding_x + 72, y), code, font=font, fill="#e5e7eb")
        y += line_height

    out_path = OUT_DIR / snippet["name"]
    image.save(out_path)
    print(out_path)


def main():
    for snippet in SNIPPETS:
        draw_code_screenshot(snippet)


if __name__ == "__main__":
    main()
