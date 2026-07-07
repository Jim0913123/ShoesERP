from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "API_and_Algorithm_Usage.docx"


API_ROWS = [
    (
        "ASP.NET Core MVC",
        "Controllers/HomeController.cs, ReportsController.cs, LocationsController.cs",
        "Handles browser page requests and returns Razor views for Dashboard, Reports, and Location Management.",
        "Used to connect each prototype screen to controller actions such as Index, Create, Edit, Details, and Delete.",
    ),
    (
        "Entity Framework Core",
        "ApplicationDbContext.cs and controllers",
        "Provides database access through DbSet models and LINQ queries.",
        "Used for inventory totals, low-stock reports, stock movements, dispatch records, supplier lists, and location records.",
    ),
    (
        "EF Core LINQ Query APIs",
        "AsNoTracking, Include, Where, OrderBy, GroupBy, Select, CountAsync, SumAsync, ToListAsync, Skip, Take",
        "Filters, joins, sorts, groups, aggregates, and paginates database records.",
        "Used to compute dashboard cards, report lists, category summaries, location utilization, and recent movement lists.",
    ),
    (
        "ASP.NET Core Authorization",
        "Program.cs, Security/AppRoles.cs, Security/WarehouseAccess.cs",
        "Restricts features based on role policies such as ViewReports, ManageLocations, and ViewStock.",
        "Used to make sure only authorized users can view reports, manage warehouse locations, process stock, or access API data.",
    ),
    (
        "Cookie Authentication",
        "Program.cs and AccountController.cs",
        "Maintains user login sessions and redirects unauthenticated users to the login page.",
        "Used so the warehouse system can identify the current user and apply role-based access rules.",
    ),
    (
        "ASP.NET Core Web API",
        "Controllers/Api/WarehouseTrackingApiController.cs",
        "Exposes JSON endpoints under /api/warehouse-tracking.",
        "Used for warehouse tracking data such as summary, items, item locations, stock locations, and movements.",
    ),
    (
        "Anti-forgery Validation",
        "LocationsController.cs and form post actions",
        "Validates form submissions before saving create, edit, and delete changes.",
        "Used to protect POST operations from unauthorized form requests.",
    ),
    (
        "SQL Server Provider",
        "Program.cs and RedondoMvcapp.csproj",
        "Configures EF Core to use SQL Server with UseSqlServer and the DefaultConnection connection string.",
        "Used as the main persistence layer for inventory, dispatch, location, adjustment, cycle count, and audit data.",
    ),
]


ALGO_ROWS = [
    (
        "Date Filtering Algorithm",
        "Models/DateFilterViewModel.cs",
        "Converts quick filters such as Today, Last 7 Days, Last 30 Days, This Month, or Custom Date Range into start and end dates.",
        "Dashboard and Reports use it to filter stock movements and dispatches by date.",
    ),
    (
        "Pagination Algorithm",
        "Models/PaginatedList.cs",
        "Counts total records, calculates total pages, clamps invalid page numbers, then applies Skip and Take.",
        "Reports and Location Management use it to show manageable page-by-page lists.",
    ),
    (
        "Low-stock Detection",
        "HomeController.cs and ReportsController.cs",
        "Checks items where Quantity is less than or equal to ReorderLevel.",
        "Used for dashboard alerts and the Low Stock Report.",
    ),
    (
        "Inventory Value Calculation",
        "HomeController.cs and Reports views",
        "Multiplies item Price by item Quantity, then sums the result.",
        "Used to display total inventory value on Dashboard and Reports.",
    ),
    (
        "Pending Dispatch Detection",
        "HomeController.cs",
        "Counts dispatches whose status is not Delivered, Cancelled, or Rejected.",
        "Used to show open outbound orders and pending dispatch cards.",
    ),
    (
        "Warehouse Scope Filtering",
        "Security/WarehouseAccess.cs",
        "Checks the signed-in user's assigned warehouse claim and filters location, movement, dispatch, adjustment, and cycle count queries.",
        "Used to prevent non-global users from accessing records outside their assigned warehouse.",
    ),
    (
        "Location Utilization Calculation",
        "WarehouseTrackingApiController.cs",
        "Groups item stock by StockLocationId, subtracts used quantity from capacity, and calculates utilization percentage.",
        "Used by warehouse tracking APIs to show capacity, used quantity, available quantity, and utilization percent.",
    ),
    (
        "Item Stock Location Backfill",
        "WarehouseTrackingApiController.cs",
        "Ensures every item with quantity has an ItemStockLocation record by using current location, latest movement location, or round-robin fallback.",
        "Used before API responses so tracking data remains complete even when older item records lack location rows.",
    ),
]


ENDPOINT_ROWS = [
    ("GET", "/api/warehouse-tracking/summary", "Returns total items, total quantity, total locations, active locations, and misplaced movement count."),
    ("GET", "/api/warehouse-tracking/items?search=&take=", "Returns searchable item tracking data with current location and stock-by-location details."),
    ("GET", "/api/warehouse-tracking/items/{id}", "Returns one item with its tracking and location-stock details."),
    ("GET", "/api/warehouse-tracking/locations", "Returns warehouse locations with capacity, used quantity, available quantity, and utilization percentage."),
    ("GET", "/api/warehouse-tracking/items/{id}/locations", "Returns all positive-quantity locations for a selected item."),
    ("GET", "/api/warehouse-tracking/movements?misplacedOnly=&take=", "Returns recent movement records, optionally limited to misplaced stock movements."),
]


def shade_cell(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_text(cell, text, bold=False, size=8.5):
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
    run = title.add_run("API and Algorithm Usage")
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
        "This document lists the APIs and algorithms used in the prototype source code and explains their specific role in the showcased warehouse functionality."
    )


def add_table(doc, headers, rows, widths):
    table = doc.add_table(rows=1, cols=len(headers))
    table.style = "Table Grid"
    for idx, header in enumerate(headers):
        table.rows[0].cells[idx].width = widths[idx]
        shade_cell(table.rows[0].cells[idx], "E8EEF5")
        set_cell_text(table.rows[0].cells[idx], header, bold=True, size=8.5)

    for row_data in rows:
        row = table.add_row()
        for idx, text in enumerate(row_data):
            row.cells[idx].width = widths[idx]
            set_cell_text(row.cells[idx], text, size=8.2)

    return table


def main():
    doc = Document()
    configure(doc)
    add_title(doc)

    doc.add_heading("APIs Used", level=1)
    add_table(
        doc,
        ["API / Framework", "Source Code", "Role", "Specific Use"],
        API_ROWS,
        [Inches(1.45), Inches(1.65), Inches(1.55), Inches(1.85)],
    )

    doc.add_page_break()
    doc.add_heading("Web API Endpoints", level=1)
    doc.add_paragraph("These are the JSON API routes exposed by the WarehouseTrackingApiController.")
    add_table(
        doc,
        ["Method", "Endpoint", "Purpose"],
        ENDPOINT_ROWS,
        [Inches(0.8), Inches(2.6), Inches(3.1)],
    )

    doc.add_heading("Algorithms Used", level=1)
    add_table(
        doc,
        ["Algorithm", "Source Code", "How It Works", "Where It Is Used"],
        ALGO_ROWS,
        [Inches(1.35), Inches(1.45), Inches(1.9), Inches(1.8)],
    )

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
