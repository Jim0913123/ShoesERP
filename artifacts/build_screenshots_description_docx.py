from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Screenshots_and_Description_Source_Code.docx"


screens = [
    {
        "label": "Figure 1. Dashboard Command Center",
        "image": ROOT / "obj" / "verify-build" / "dashboard-redesign.png",
        "screen": "Dashboard",
        "source": "Controllers/HomeController.cs; Views/Home/Index.cshtml; Models/DashboardViewModel.cs",
        "description": (
            "This screen gives the warehouse manager a one-page operational view of inventory volume, "
            "low-stock risk, pending dispatches, stock health, category distribution, and inventory value."
        ),
        "api": [
            "ASP.NET Core MVC action: HomeController.Index receives optional quickFilter, dateFrom, and dateTo query parameters.",
            "Entity Framework Core API: AsNoTracking, Include, Where, GroupBy, SumAsync, CountAsync, ToListAsync, and Take retrieve and aggregate Items, StockMovements, Dispatches, and ItemStockLocations.",
            "Date filtering algorithm: DateFilterViewModel.FromRequest normalizes preset/custom dates, then Apply adds >= start and < end predicates to movement and dispatch queries.",
            "Aggregation algorithm: LINQ grouping calculates category totals, stock health, low-stock count, pending dispatch count, and inventory value."
        ],
        "process": [
            "The user opens the Dashboard route after login.",
            "The controller builds a DateFilterViewModel from the request and applies it to stock movement and dispatch queries.",
            "Inventory, movement, location, and dispatch records are loaded through EF Core without change tracking for read performance.",
            "The controller fills DashboardViewModel with totals, recent movements, category summaries, location summaries, and alert lists.",
            "The Razor view renders metric cards, the category bar chart, inventory summary cards, and action buttons for inventory workflows."
        ],
    },
    {
        "label": "Figure 2. Dashboard Pagination and Alerts",
        "image": ROOT / "obj" / "verify-build" / "dashboard-pagination.png",
        "screen": "Dashboard detail area",
        "source": "Views/Home/Index.cshtml; Models/PaginatedList.cs; Controllers/HomeController.cs",
        "description": (
            "This lower dashboard section shows recent stock activity, low-stock alerts, category pagination, "
            "and the pending dispatch shortcut for warehouse follow-up."
        ),
        "api": [
            "Entity Framework Core API: ordered movement queries use Include to display item and location details beside each recent activity row.",
            "Pagination algorithm: PaginatedList<T>.CreateAsync computes CountAsync, TotalPages, safe page number clamping, Skip, and Take.",
            "Low-stock algorithm: Items where Quantity <= ReorderLevel are ordered by remaining quantity so urgent items appear first.",
            "Dispatch status algorithm: dispatches are counted as pending when status is not Delivered, Cancelled, or Rejected."
        ],
        "process": [
            "The dashboard receives the same filtered movement and dispatch data from HomeController.Index.",
            "The view separates summary information into recent movement, alert, pagination, and pending dispatch sections.",
            "Pagination controls use the current page index and total pages to enable or disable Previous and Next.",
            "Managers can review recent stock movement, identify items below reorder level, and jump to dispatch review from the same screen."
        ],
    },
    {
        "label": "Figure 3. Stock Location Management",
        "image": ROOT / "obj" / "verify-build" / "module-buttons-right.png",
        "screen": "Stock Location Management",
        "source": "Controllers/LocationsController.cs; Views/Locations/Index.cshtml; Models/StockLocation.cs",
        "description": (
            "This screen lists warehouse locations and supports location creation, editing, deletion, search, "
            "status review, and page-by-page browsing."
        ),
        "api": [
            "ASP.NET Core Authorization API: ManageLocations policy protects Index, Create, Edit, Details, and Delete actions.",
            "Entity Framework Core API: StockLocations are queried with AsNoTracking, optional Where search filters, and ordered by Warehouse then Zone.",
            "Pagination algorithm: PaginatedList<StockLocation>.CreateAsync limits the displayed location rows to five per page.",
            "Normalization algorithm: NormalizeWarehousePlace sets aisle, rack, shelf, and bin to N/A before saving simplified warehouse-place records."
        ],
        "process": [
            "An authorized admin opens the Locations module.",
            "If a search term is supplied, the query filters by warehouse, zone, or status.",
            "The ordered query is passed to PaginatedList so the table displays a stable five-row page.",
            "Create and Edit posts validate anti-forgery tokens, normalize unused place fields, save through EF Core, and redirect back to the list.",
            "Delete removes the selected StockLocation and returns the user to the management table."
        ],
    },
    {
        "label": "Figure 4. Operational Reports",
        "image": ROOT / "obj" / "verify-build" / "reports-redesign.png",
        "screen": "Reports",
        "source": "Controllers/ReportsController.cs; Views/Reports/Index.cshtml; Models/DateFilterViewModel.cs; Models/PaginatedList.cs",
        "description": (
            "This screen consolidates reporting data for inventory value, stock count, low-stock risk, supplier coverage, "
            "dispatch records, and recent stock movement."
        ),
        "api": [
            "ASP.NET Core Authorization API: ViewReports policy limits report access to permitted roles.",
            "Entity Framework Core API: Items, Suppliers, StockMovements, and Dispatches are queried with AsNoTracking, Include, OrderBy, Count, and Take.",
            "Date filtering algorithm: DateFilterViewModel applies preset or custom ranges to stock movement and dispatch report queries.",
            "Search algorithm: optional lowStockSearch and movementSearch values filter item, SKU, brand, category, movement type, reference, remarks, and location fields.",
            "Pagination algorithm: separate PaginatedList instances paginate low-stock items and recent stock movements independently."
        ],
        "process": [
            "The user opens Reports with optional date, search, and page query parameters.",
            "The controller loads sorted item and supplier lists, then filters low-stock items where Quantity <= ReorderLevel.",
            "Movement records are filtered by date and optional search terms, including related item and stock location data.",
            "Low-stock and movement collections are paginated separately at five records per page.",
            "The Razor view presents summary cards and side-by-side report lists for quick operational review."
        ],
    },
]


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_text(cell, text, bold=False):
    cell.text = ""
    p = cell.paragraphs[0]
    run = p.add_run(text)
    run.bold = bold
    run.font.name = "Calibri"
    run.font.size = Pt(9.5)


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.paragraph_format.space_after = Pt(3)
        p.paragraph_format.line_spacing = 1.15
        run = p.add_run(item)
        run.font.name = "Calibri"
        run.font.size = Pt(10)


def add_metadata_table(doc, screen):
    table = doc.add_table(rows=3, cols=2)
    table.style = "Table Grid"
    widths = [Inches(1.55), Inches(4.75)]
    rows = [
        ("Screen", screen["screen"]),
        ("Source Code", screen["source"]),
        ("Purpose", screen["description"]),
    ]
    for row, (label, value) in zip(table.rows, rows):
        row.cells[0].width = widths[0]
        row.cells[1].width = widths[1]
        set_cell_shading(row.cells[0], "E8EEF5")
        set_cell_text(row.cells[0], label, bold=True)
        set_cell_text(row.cells[1], value)


def configure_styles(doc):
    section = doc.sections[0]
    section.top_margin = Inches(1)
    section.bottom_margin = Inches(1)
    section.left_margin = Inches(1)
    section.right_margin = Inches(1)
    section.header_distance = Inches(0.492)
    section.footer_distance = Inches(0.492)

    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(11)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.10

    for name, size, color, before, after in [
        ("Heading 1", 16, "2E74B5", 16, 8),
        ("Heading 2", 13, "2E74B5", 12, 6),
        ("Heading 3", 12, "1F4D78", 8, 4),
    ]:
        style = styles[name]
        style.font.name = "Calibri"
        style.font.size = Pt(size)
        style.font.color.rgb = RGBColor.from_string(color)
        style.paragraph_format.space_before = Pt(before)
        style.paragraph_format.space_after = Pt(after)
        style.paragraph_format.keep_with_next = True


def main():
    doc = Document()
    configure_styles(doc)

    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.paragraph_format.space_after = Pt(3)
    run = title.add_run("Screenshots and Description (Source Code)")
    run.bold = True
    run.font.name = "Calibri"
    run.font.size = Pt(22)
    run.font.color.rgb = RGBColor.from_string("0B2545")

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    subtitle.paragraph_format.space_after = Pt(12)
    sub = subtitle.add_run("Chupatos Warehouse ERP Prototype Documentation")
    sub.font.name = "Calibri"
    sub.font.size = Pt(11)
    sub.font.color.rgb = RGBColor.from_string("555555")

    intro = doc.add_paragraph(
        "This section documents prototype screens from the MVC source code. Each entry includes a labeled screenshot, "
        "a short description, the APIs or algorithms used, and the process flow behind the showcased functionality."
    )
    intro.paragraph_format.line_spacing = 1.10

    for index, screen in enumerate(screens):
        if index:
            doc.add_page_break()

        doc.add_heading(screen["label"], level=1)
        image_paragraph = doc.add_paragraph()
        image_paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
        image_paragraph.paragraph_format.keep_with_next = True
        image_paragraph.add_run().add_picture(str(screen["image"]), width=Inches(6.35))

        caption = doc.add_paragraph()
        caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
        caption.paragraph_format.space_after = Pt(8)
        cap = caption.add_run(screen["label"])
        cap.italic = True
        cap.font.name = "Calibri"
        cap.font.size = Pt(9)
        cap.font.color.rgb = RGBColor.from_string("555555")

        add_metadata_table(doc, screen)

        doc.add_heading("API/Algo Usage", level=2)
        add_bullets(doc, screen["api"])

        doc.add_heading("Process: How It Works", level=2)
        for step_number, step in enumerate(screen["process"], 1):
            p = doc.add_paragraph(style="List Number")
            p.paragraph_format.space_after = Pt(3)
            p.paragraph_format.line_spacing = 1.15
            run = p.add_run(step)
            run.font.name = "Calibri"
            run.font.size = Pt(10)

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
