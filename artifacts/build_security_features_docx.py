from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Security_Features.docx"


FEATURES = [
    (
        "Cookie-based Authentication",
        "Program.cs; Controllers/AccountController.cs",
        "The system uses ASP.NET Core cookie authentication to keep users signed in after successful login.",
        "Login creates a ClaimsPrincipal and calls SignInAsync. Logout calls SignOutAsync. The cookie redirects unauthenticated users to /Account/Login.",
    ),
    (
        "Global Login Requirement",
        "Program.cs",
        "All MVC pages require an authenticated user by default.",
        "AddControllersWithViews adds an AuthorizeFilter with RequireAuthenticatedUser, so pages are protected unless explicitly marked AllowAnonymous.",
    ),
    (
        "Role-based Authorization",
        "Program.cs; Security/AppRoles.cs",
        "Different user roles are allowed to access different modules.",
        "Policies such as ManageLocations, ViewReports, ViewStock, ManageDispatch, and ApproveAdjustments use RequireRole to restrict actions.",
    ),
    (
        "Protected Controller Actions",
        "Controllers/*.cs",
        "Controllers use [Authorize] attributes to protect inventory, reports, dispatch, stock, warehouse tracking, and admin actions.",
        "Users cannot open restricted controller actions unless their role satisfies the required policy.",
    ),
    (
        "Warehouse-scoped Access Control",
        "Security/WarehouseAccess.cs",
        "Non-global users are limited to their assigned warehouse.",
        "WarehouseAccess reads the warehouse_id claim and applies query filters to locations, stock locations, stock movements, dispatches, adjustments, and cycle counts.",
    ),
    (
        "Failed-login Lockout",
        "Controllers/AccountController.cs",
        "The login process tracks failed attempts and temporarily locks repeated failures.",
        "After 10 failed attempts, the username or unregistered IP attempt key is locked for 15 minutes.",
    ),
    (
        "Anti-forgery Protection",
        "Controllers/*.cs; Views/Account/Login.cshtml",
        "POST actions validate anti-forgery tokens before accepting form submissions.",
        "Create, edit, delete, login, logout, password reset, password change, approval, and status-changing actions use [ValidateAntiForgeryToken].",
    ),
    (
        "Audit Logging",
        "Data/ApplicationDbContext.cs; Controllers/AccountController.cs",
        "The system records user actions and changed values for accountability.",
        "SaveChangesAsync builds audit logs for create, update, and delete operations. Login and logout actions are also recorded manually.",
    ),
    (
        "HTTPS and Error Handling",
        "Program.cs",
        "The request pipeline redirects HTTP to HTTPS and enables HSTS outside development.",
        "UseHttpsRedirection, UseHsts, and UseExceptionHandler help protect traffic and avoid exposing raw errors in production.",
    ),
    (
        "Local Return URL Validation",
        "Controllers/AccountController.cs",
        "Login redirects only to safe local return URLs.",
        "The controller checks Url.IsLocalUrl before redirecting, reducing open-redirect risk.",
    ),
]


POLICIES = [
    ("ManageEverything", "Super Admin", "Full administrative access."),
    ("ViewInventory", "Super Admin, Admin, Inventory Staff", "View inventory item records."),
    ("ManageInventory", "Super Admin, Admin, Inventory Staff", "Create, edit, and delete inventory records."),
    ("ManageLocations", "Super Admin, Admin", "Manage warehouse locations and supplier records."),
    ("ViewStock", "Super Admin, Admin, Inventory Staff", "View warehouse tracking and stock data APIs."),
    ("ProcessStock", "Super Admin, Admin, Inventory Staff", "Process stock in/out actions."),
    ("ViewDispatch", "Super Admin, Admin, Dispatch Staff", "View dispatch records."),
    ("RequestDispatch", "Super Admin, Dispatch Staff", "Create/request dispatch records."),
    ("ManageDispatch", "Super Admin", "Approve, cancel, and manage dispatch operations."),
    ("ViewReports", "Super Admin, Admin, Dispatch Staff, Auditor", "View operational reports."),
    ("ViewAuditLog", "Super Admin, Admin, Inventory Staff, Auditor", "View audit log and stock activity records."),
]


PROCESS_STEPS = [
    "The user opens the system and is redirected to the login page if not authenticated.",
    "The login form posts credentials with an anti-forgery token.",
    "AccountController checks failed-attempt lockout rules, validates the user, builds identity claims, and signs in with a cookie.",
    "The user's role and warehouse assignment are stored as claims.",
    "Global authorization requires authentication for protected MVC pages.",
    "Controller-level policies check whether the user's role can access the requested module.",
    "WarehouseAccess applies warehouse claim filters so scoped users see only allowed warehouse records.",
    "When data changes are saved, ApplicationDbContext records audit log entries with user, role, module, old value, new value, warehouse, timestamp, and IP address.",
]


LIMITATIONS = [
    "The current prototype stores demo user accounts in an in-memory dictionary inside AccountController.",
    "Demo passwords are plain text in the source code for school/prototype testing.",
    "For production, the system should move users to a database-backed identity store, hash passwords, enforce stronger password rules, and protect secrets through configuration or environment variables.",
]


def shade_cell(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_text(cell, text, bold=False, size=8.3):
    cell.text = ""
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.05
    run = p.add_run(text)
    run.bold = bold
    run.font.name = "Calibri"
    run.font.size = Pt(size)


def configure(doc):
    section = doc.sections[0]
    section.top_margin = Inches(1)
    section.bottom_margin = Inches(1)
    section.left_margin = Inches(1)
    section.right_margin = Inches(1)
    section.header_distance = Inches(0.492)
    section.footer_distance = Inches(0.492)

    normal = doc.styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(11)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.10

    for style_name, size, color, before, after in [
        ("Heading 1", 16, "2E74B5", 16, 8),
        ("Heading 2", 13, "2E74B5", 12, 6),
    ]:
        style = doc.styles[style_name]
        style.font.name = "Calibri"
        style.font.size = Pt(size)
        style.font.color.rgb = RGBColor.from_string(color)
        style.paragraph_format.space_before = Pt(before)
        style.paragraph_format.space_after = Pt(after)
        style.paragraph_format.keep_with_next = True


def add_title(doc):
    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.paragraph_format.space_after = Pt(3)
    run = title.add_run("Security Features")
    run.bold = True
    run.font.name = "Calibri"
    run.font.size = Pt(22)
    run.font.color.rgb = RGBColor.from_string("0B2545")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    subtitle.paragraph_format.space_after = Pt(12)
    run = subtitle.add_run("Chupatos Warehouse ERP Prototype")
    run.font.name = "Calibri"
    run.font.size = Pt(11)
    run.font.color.rgb = RGBColor.from_string("555555")

    doc.add_paragraph(
        "This section documents the security features implemented in the MVC source code, including authentication, authorization, warehouse access control, anti-forgery validation, and audit logging."
    )


def add_table(doc, headers, rows, widths):
    table = doc.add_table(rows=1, cols=len(headers))
    table.style = "Table Grid"
    for idx, header in enumerate(headers):
        table.rows[0].cells[idx].width = widths[idx]
        shade_cell(table.rows[0].cells[idx], "E8EEF5")
        set_cell_text(table.rows[0].cells[idx], header, bold=True, size=8.4)

    for row_data in rows:
        row = table.add_row()
        for idx, text in enumerate(row_data):
            row.cells[idx].width = widths[idx]
            set_cell_text(row.cells[idx], text, size=8.0)


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.15
        run = p.add_run(item)
        run.font.name = "Calibri"
        run.font.size = Pt(10)


def add_numbered(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Number")
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.15
        run = p.add_run(item)
        run.font.name = "Calibri"
        run.font.size = Pt(10)


def main():
    doc = Document()
    configure(doc)
    add_title(doc)

    doc.add_heading("Security Features Used", level=1)
    add_table(
        doc,
        ["Security Feature", "Source Code", "Description", "How It Works"],
        FEATURES,
        [Inches(1.35), Inches(1.45), Inches(1.65), Inches(2.05)],
    )

    doc.add_page_break()
    doc.add_heading("Role and Policy Matrix", level=1)
    add_table(
        doc,
        ["Policy", "Allowed Roles", "Purpose"],
        POLICIES,
        [Inches(1.55), Inches(2.35), Inches(2.6)],
    )

    doc.add_heading("Security Process Flow", level=1)
    add_numbered(doc, PROCESS_STEPS)

    doc.add_heading("Prototype Security Note", level=1)
    add_bullets(doc, LIMITATIONS)

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
