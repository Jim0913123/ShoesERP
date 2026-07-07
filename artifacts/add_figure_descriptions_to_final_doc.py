from pathlib import Path
from shutil import copyfile

from docx import Document
from docx.shared import Pt, RGBColor


SRC = Path(r"C:\Users\Rene\Desktop\Redondo_final docs it15.docx")
OUT = Path(r"C:\Users\Rene\Desktop\Redondo_final docs it15_with_figure_descriptions.docx")


DESCRIPTIONS = {
    12: "Description: This figure shows the official Chupatos logo used for the warehouse ERP system branding. It identifies the project as a shoe warehouse management system and is used as the visual identity of the application.",
    16: "Description: This use case diagram presents the role-based access design of the Warehouse ERP system. It shows the major users, including Admin, Warehouse Manager, Inventory Staff, Dispatch Staff, and Auditor, and connects each role to the system functions they are allowed to perform.",
    19: "Description: This figure shows the login screen of the Chupatos Warehouse Management System. Users enter their username and password, may choose Remember Me, and can access the forgot-password option before signing in.",
    20: "Description: This figure shows the dashboard screen. It summarizes warehouse performance through cards for total products, low stock, pending dispatch, inventory value, stock-in today, and dispatch today, with charts and alerts for quick monitoring.",
    21: "Description: This figure shows the inventory management screen. It displays item totals, low-stock count, total quantity, inventory value, search and filter controls, and a product list table for managing shoe inventory records.",
    22: "Description: This figure shows the dispatch monitoring screen. It tracks shipments, pending orders, scheduled dispatches, failed deliveries, completed deliveries, active workflow, success rate, and dispatch cost, with a search area for dispatch orders.",
    23: "Description: This figure shows the cycle count module. It allows users to monitor count schedules, pending reviews, open counts, posted counts, and the cycle count register used for inventory checking and variance review.",
    24: "Figure 1. Dashboard Source Code\nDescription: This backend figure shows the HomeController dashboard logic. The code applies date filters, loads item, movement, dispatch, and stock-location data through Entity Framework Core, then computes dashboard totals, low-stock count, dispatch count, inventory value, movement trends, and location summaries.",
    26: "Description: This backend figure shows the ReportsController source code. The code prepares the reports page by filtering low-stock items, searching movement records, applying date ranges, loading suppliers, and paginating report data.",
    27: "Description: This backend figure shows the LocationsController source code. It handles stock location listing, searching, pagination, details, create, edit, and delete actions while protecting the module with authorization policies and anti-forgery validation.",
    28: "Description: This backend figure shows the shared PaginatedList algorithm. It counts records, calculates total pages, clamps the requested page number to a valid range, and uses Skip and Take to return only the records for the current page.",
    30: "Description: This API figure shows the Program.cs framework setup. It configures Entity Framework Core with SQL Server, cookie authentication, role-based authorization policies, global authenticated access, HTTPS redirection, and the MVC request pipeline.",
    31: "Description: This API figure shows the Warehouse Tracking API endpoints. The controller exposes JSON routes for warehouse summary data, searchable item tracking, and individual item details while requiring the ViewStock authorization policy.",
    32: "Description: This API figure shows the Warehouse Tracking API logic for locations and stock movements. It calculates location capacity usage, available quantity, utilization percentage, item location stock, and recent movement records including misplaced-stock filtering.",
    33: "Description: This algorithm figure shows the DateFilterViewModel. It converts quick filters and custom date ranges into start and end dates, then applies those ranges as query predicates for dashboard and report data.",
    34: "Description: This security figure shows the authentication and authorization setup in Program.cs. It defines cookie login paths, access-denied behavior, role-based policies, global authenticated access, and middleware for authentication and authorization.",
    35: "Description: This security figure shows the login, claims, cookie sign-in, and failed-login lockout code. The AccountController validates credentials, records failed attempts, locks repeated failures, creates role and warehouse claims, and signs in the user with a cookie.",
    36: "Description: This security figure shows logout and password-protection code. It includes forgot-password handling, logout audit logging, cookie sign-out, password change validation, and helper functions for failed-attempt tracking.",
    37: "Description: This security figure shows the role and policy constants. It defines user roles such as Super Admin, Admin, Inventory Staff, Dispatch Staff, and Auditor, plus policy names used by controller authorization attributes.",
}


def add_description(cell, text):
    # Avoid duplicate insertion if the script is run more than once on the output.
    existing = "\n".join(p.text for p in cell.paragraphs)
    if "Description:" in existing and text.split("Description:", 1)[-1].strip()[:40] in existing:
        return

    for line in text.split("\n"):
        p = cell.add_paragraph()
        p.paragraph_format.space_before = Pt(4)
        p.paragraph_format.space_after = Pt(4)
        if line.startswith("Figure "):
            run = p.add_run(line)
            run.bold = True
            run.font.size = Pt(10)
            run.font.color.rgb = RGBColor(31, 78, 121)
            continue

        if line.startswith("Description:"):
            label = p.add_run("Description: ")
            label.bold = True
            label.font.size = Pt(10)
            body = p.add_run(line.replace("Description: ", "", 1))
            body.font.size = Pt(10)
        else:
            run = p.add_run(line)
            run.font.size = Pt(10)


def main():
    copyfile(SRC, OUT)
    doc = Document(OUT)
    table = doc.tables[0]

    for row_number, description in DESCRIPTIONS.items():
        row = table.rows[row_number - 1]
        target_cell = row.cells[1] if len(row.cells) > 1 else row.cells[0]
        add_description(target_cell, description)

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
