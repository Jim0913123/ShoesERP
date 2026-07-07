from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "artifacts" / "security-code-screenshots"
OUT_DIR.mkdir(parents=True, exist_ok=True)


SNIPPETS = [
    {
        "name": "security-program-auth-policies.png",
        "title": "Authentication and Authorization Setup",
        "file": ROOT / "Program.cs",
        "start": 1,
        "end": 78,
    },
    {
        "name": "security-account-login-lockout.png",
        "title": "Login, Claims, Cookie Sign-in, and Lockout",
        "file": ROOT / "Controllers" / "AccountController.cs",
        "start": 12,
        "end": 120,
    },
    {
        "name": "security-account-password-logout.png",
        "title": "Logout, Password Reset, and Password Change Protection",
        "file": ROOT / "Controllers" / "AccountController.cs",
        "start": 122,
        "end": 226,
    },
    {
        "name": "security-roles-policies-code.png",
        "title": "Role and Policy Constants",
        "file": ROOT / "Security" / "AppRoles.cs",
        "start": 1,
        "end": 25,
    },
    {
        "name": "security-warehouse-access-code.png",
        "title": "Warehouse-scoped Access Control",
        "file": ROOT / "Security" / "WarehouseAccess.cs",
        "start": 1,
        "end": 106,
    },
    {
        "name": "security-audit-log-code.png",
        "title": "Automatic Audit Logging",
        "file": ROOT / "Data" / "ApplicationDbContext.cs",
        "start": 199,
        "end": 286,
    },
]


def load_font(size: int):
    for candidate in [
        Path("C:/Windows/Fonts/consola.ttf"),
        Path("C:/Windows/Fonts/cour.ttf"),
        Path("C:/Windows/Fonts/lucon.ttf"),
    ]:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def text_width(draw, text, font):
    return draw.textbbox((0, 0), text, font=font)[2]


def draw_code_screenshot(snippet):
    font = load_font(17)
    title_font = load_font(22)
    small_font = load_font(14)
    scratch = ImageDraw.Draw(Image.new("RGB", (1, 1)))

    lines = snippet["file"].read_text(encoding="utf-8").splitlines()
    selected = [
        f"{line_no:4}: {lines[line_no - 1]}"
        for line_no in range(snippet["start"], min(snippet["end"], len(lines)) + 1)
    ]

    line_height = 24
    padding_x = 28
    padding_y = 24
    header_height = 78
    max_line_width = max(text_width(scratch, line, font) for line in selected)
    width = min(max(max_line_width + padding_x * 2, 1300), 2200)
    height = header_height + (len(selected) * line_height) + padding_y

    image = Image.new("RGB", (width, height), "#0f172a")
    draw = ImageDraw.Draw(image)
    draw.rectangle([(0, 0), (width, header_height)], fill="#111827")
    draw.text((padding_x, 14), snippet["title"], font=title_font, fill="#f8fafc")
    draw.text(
        (padding_x, 47),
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
