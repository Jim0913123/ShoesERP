from pathlib import Path
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "artifacts" / "security-feature-pictures"
OUT_DIR.mkdir(parents=True, exist_ok=True)


FEATURES = [
    ("Cookie-based Authentication", "Uses ASP.NET Core cookie authentication to keep users signed in after login."),
    ("Global Login Requirement", "MVC pages require authenticated users by default through a global AuthorizeFilter."),
    ("Role-based Authorization", "Policies restrict modules by role, such as Admin, Inventory Staff, Dispatch Staff, and Auditor."),
    ("Protected Controller Actions", "Controllers use Authorize policies for inventory, reports, dispatch, stock, and API actions."),
    ("Warehouse-scoped Access", "Non-global users are filtered to records from their assigned warehouse only."),
    ("Failed-login Lockout", "After 10 failed login attempts, the account or IP attempt key is locked for 15 minutes."),
    ("Anti-forgery Protection", "POST actions validate anti-forgery tokens before saving form changes."),
    ("Audit Logging", "Create, update, delete, login, and logout actions are logged with user, role, values, time, and IP."),
    ("HTTPS and Error Handling", "The pipeline uses HTTPS redirection, HSTS outside development, and production error handling."),
    ("Local Return URL Validation", "Login redirects only to local URLs to reduce open-redirect risk."),
]

POLICIES = [
    ("ManageEverything", "Super Admin"),
    ("ViewInventory", "Super Admin, Admin, Inventory Staff"),
    ("ManageInventory", "Super Admin, Admin, Inventory Staff"),
    ("ManageLocations", "Super Admin, Admin"),
    ("ViewStock", "Super Admin, Admin, Inventory Staff"),
    ("ProcessStock", "Super Admin, Admin, Inventory Staff"),
    ("ViewDispatch", "Super Admin, Admin, Dispatch Staff"),
    ("RequestDispatch", "Super Admin, Dispatch Staff"),
    ("ManageDispatch", "Super Admin"),
    ("ViewReports", "Super Admin, Admin, Dispatch Staff, Auditor"),
    ("ViewAuditLog", "Super Admin, Admin, Inventory Staff, Auditor"),
]

FLOW = [
    "User opens the system and is redirected to Login if unauthenticated.",
    "Login form posts credentials with anti-forgery protection.",
    "AccountController checks failed-attempt lockout and validates the user.",
    "The app creates claims for username, role, and assigned warehouse.",
    "Cookie authentication signs in the user and keeps the session active.",
    "Authorization policies check if the user's role can access the module.",
    "WarehouseAccess filters records for warehouse-scoped users.",
    "ApplicationDbContext records audit logs when protected data changes.",
]

NOTE = [
    "Prototype note: demo accounts are stored in-memory for school testing.",
    "Demo passwords are plain text in AccountController.",
    "Production should use database-backed identity, password hashing, and secret-safe configuration.",
]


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
H2 = font(30, True)
BODY = font(22)
BODY_BOLD = font(22, True)
SMALL = font(18)


def wrap_text(draw, text, fnt, max_width):
    words = text.split()
    lines = []
    current = ""
    for word in words:
        trial = word if not current else f"{current} {word}"
        if draw.textbbox((0, 0), trial, font=fnt)[2] <= max_width:
            current = trial
        else:
            if current:
                lines.append(current)
            current = word
    if current:
        lines.append(current)
    return lines


def rounded_card(draw, box, fill="#ffffff", outline="#d8e0ea"):
    draw.rounded_rectangle(box, radius=18, fill=fill, outline=outline, width=2)


def draw_header(draw, title, subtitle):
    draw.rectangle((0, 0, 1600, 170), fill="#0f172a")
    draw.text((80, 42), title, font=TITLE, fill="#f8fafc")
    draw.text((82, 105), subtitle, font=SUBTITLE, fill="#cbd5e1")


def save_features():
    img = Image.new("RGB", (1600, 2200), "#f4f7fb")
    draw = ImageDraw.Draw(img)
    draw_header(draw, "Security Features", "Chupatos Warehouse ERP Prototype")
    draw.text((80, 220), "Security Features Used", font=H2, fill="#0b2545")

    x_positions = [80, 820]
    y = 280
    card_w = 700
    card_h = 160
    for idx, (name, desc) in enumerate(FEATURES):
        x = x_positions[idx % 2]
        if idx and idx % 2 == 0:
            y += card_h + 28
        rounded_card(draw, (x, y, x + card_w, y + card_h))
        draw.ellipse((x + 26, y + 30, x + 70, y + 74), fill="#ff7043")
        draw.text((x + 41, y + 37), str(idx + 1), font=SMALL, fill="#ffffff", anchor="mm")
        draw.text((x + 92, y + 26), name, font=BODY_BOLD, fill="#0f172a")
        desc_lines = wrap_text(draw, desc, BODY, card_w - 120)
        ty = y + 66
        for line in desc_lines[:3]:
            draw.text((x + 92, ty), line, font=BODY, fill="#334155")
            ty += 28

    draw.text((80, 1220), "Prototype Security Note", font=H2, fill="#0b2545")
    rounded_card(draw, (80, 1280, 1520, 1535), fill="#fff7ed", outline="#fed7aa")
    ty = 1320
    for item in NOTE:
        draw.text((120, ty), "-", font=BODY_BOLD, fill="#c2410c")
        for line in wrap_text(draw, item, BODY, 1300):
            draw.text((150, ty), line, font=BODY, fill="#7c2d12")
            ty += 32
        ty += 10

    draw.text((80, 1620), "Source Code References", font=H2, fill="#0b2545")
    refs = [
        "Program.cs",
        "Controllers/AccountController.cs",
        "Security/AppRoles.cs",
        "Security/WarehouseAccess.cs",
        "Data/ApplicationDbContext.cs",
        "Controllers/*.cs with [Authorize] and [ValidateAntiForgeryToken]",
    ]
    rounded_card(draw, (80, 1680, 1520, 2050))
    ty = 1725
    for ref in refs:
        draw.text((125, ty), ref, font=BODY, fill="#334155")
        ty += 48

    path = OUT_DIR / "security-features-overview.png"
    img.save(path)
    print(path)


def save_policy_matrix():
    img = Image.new("RGB", (1600, 1900), "#f4f7fb")
    draw = ImageDraw.Draw(img)
    draw_header(draw, "Security Policy Matrix", "Roles allowed per authorization policy")
    x, y = 80, 230
    w_policy, w_roles = 460, 900
    row_h = 105
    draw.rounded_rectangle((x, y, x + w_policy + w_roles, y + row_h), radius=14, fill="#0b2545")
    draw.text((x + 30, y + 34), "Policy", font=BODY_BOLD, fill="#ffffff")
    draw.text((x + w_policy + 30, y + 34), "Allowed Roles", font=BODY_BOLD, fill="#ffffff")
    y += row_h
    for idx, (policy, roles) in enumerate(POLICIES):
        fill = "#ffffff" if idx % 2 == 0 else "#eef4fb"
        draw.rectangle((x, y, x + w_policy + w_roles, y + row_h), fill=fill, outline="#d8e0ea")
        draw.text((x + 30, y + 34), policy, font=BODY_BOLD, fill="#0f172a")
        role_lines = wrap_text(draw, roles, BODY, w_roles - 60)
        ty = y + 25
        for line in role_lines:
            draw.text((x + w_policy + 30, ty), line, font=BODY, fill="#334155")
            ty += 30
        y += row_h

    path = OUT_DIR / "security-policy-matrix.png"
    img.save(path)
    print(path)


def save_process_flow():
    img = Image.new("RGB", (1600, 2100), "#f4f7fb")
    draw = ImageDraw.Draw(img)
    draw_header(draw, "Security Process Flow", "How authentication and authorization work")
    x, y = 140, 240
    for idx, step in enumerate(FLOW, 1):
        draw.ellipse((x, y, x + 76, y + 76), fill="#ff7043")
        draw.text((x + 38, y + 38), str(idx), font=BODY_BOLD, fill="#ffffff", anchor="mm")
        rounded_card(draw, (x + 110, y - 15, 1460, y + 115))
        ty = y + 20
        for line in wrap_text(draw, step, BODY, 1190):
            draw.text((x + 145, ty), line, font=BODY, fill="#334155")
            ty += 32
        if idx != len(FLOW):
            draw.line((x + 38, y + 80, x + 38, y + 175), fill="#94a3b8", width=4)
        y += 185

    path = OUT_DIR / "security-process-flow.png"
    img.save(path)
    print(path)


def main():
    save_features()
    save_policy_matrix()
    save_process_flow()


if __name__ == "__main__":
    main()
