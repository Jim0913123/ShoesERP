from __future__ import annotations

from pathlib import Path

from docx import Document
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "DataDictionary_Formatted.docx"


TableRows = list[tuple[str, str, str, str]]


TABLES: list[tuple[str, TableRows]] = [
    (
        "Users table",
        [
            ("UserID-PK", "Int-AI", "9", "User's ID Number"),
            ("Name", "Text", "50", "User's Full Name"),
            ("Role", "Text", "25", "User's Role/Function"),
            ("UserName", "Text", "25", "User's Name or email"),
            ("Password", "Text", "25", "User's Password"),
        ],
    ),
    (
        "Items table",
        [
            ("Id-PK", "Int-AI", "9", "Item's ID Number"),
            ("Name", "Text", "120", "Shoe/Product Name"),
            ("SKU", "Text", "40", "Stock Keeping Unit"),
            ("Barcode", "Text", "80", "Item's Barcode"),
            ("Brand", "Text", "80", "Item's Brand"),
            ("Category", "Text", "80", "Item's Category"),
            ("Size", "Text", "30", "Shoe Size"),
            ("Color", "Text", "40", "Item's Color"),
            ("Price", "Decimal", "18,2", "Item's Unit Price"),
            ("Quantity", "Int", "9", "Current Stock Quantity"),
            ("ReorderLevel", "Int", "9", "Minimum Stock Level"),
            ("Status", "Text", "30", "Item's Status"),
            ("CreatedAt", "DateTime", "-", "Date Created"),
            ("CurrentStockLocationId-FK", "Int", "9", "Current Stock Location ID Number"),
            ("LastMovementAt", "DateTime", "-", "Last Movement Date"),
            ("LastMovedBy", "Text", "80", "Last User Who Moved the Item"),
        ],
    ),
    (
        "Item Stock Locations table",
        [
            ("Id-PK", "Int-AI", "9", "Item Stock Location ID Number"),
            ("ItemId-FK", "Int", "9", "Item's ID Number"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("Quantity", "Int", "9", "Quantity Stored in Location"),
            ("UpdatedAt", "DateTime", "-", "Last Update Date"),
        ],
    ),
    (
        "Stock Locations table",
        [
            ("Id-PK", "Int-AI", "9", "Stock Location ID Number"),
            ("Warehouse", "Text", "50", "Warehouse Name"),
            ("Zone", "Text", "50", "Warehouse Zone or Place"),
            ("Aisle", "Text", "50", "Aisle Name/Number"),
            ("Rack", "Text", "50", "Rack Name/Number"),
            ("Shelf", "Text", "50", "Shelf Name/Number"),
            ("Bin", "Text", "50", "Bin Location"),
            ("Status", "Text", "30", "Location Status"),
            ("Capacity", "Int", "9", "Maximum Location Capacity"),
        ],
    ),
    (
        "Suppliers table",
        [
            ("Id-PK", "Int-AI", "9", "Supplier's ID Number"),
            ("Name", "Text", "120", "Supplier's Name"),
            ("ContactPerson", "Text", "100", "Supplier's Contact Person"),
            ("Phone", "Text", "40", "Supplier's Phone Number"),
            ("Email", "Text", "120", "Supplier's Email Address"),
            ("Address", "Text", "200", "Supplier's Address"),
            ("SuppliedItems", "Text", "200", "Brands or Items Supplied"),
        ],
    ),
    (
        "Stock Movements table",
        [
            ("Id-PK", "Int-AI", "9", "Stock Movement ID Number"),
            ("ItemId-FK", "Int", "9", "Item's ID Number"),
            ("SupplierId-FK", "Int", "9", "Supplier's ID Number"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("PreviousStockLocationId-FK", "Int", "9", "Previous Stock Location ID Number"),
            ("ExpectedStockLocationId-FK", "Int", "9", "Expected Stock Location ID Number"),
            ("ScanCode", "Text", "80", "Scanned Code"),
            ("MovedBy", "Text", "80", "Name of Person Who Moved the Stock"),
            ("SourceType", "Text", "80", "Stock In Source"),
            ("DestinationRecipient", "Text", "120", "Customer or Recipient Name"),
            ("IsMisplaced", "Boolean", "1", "Misplaced Stock Indicator"),
            ("Type", "Text", "30", "Transaction Type"),
            ("Quantity", "Int", "9", "Quantity Moved"),
            ("Reference", "Text", "120", "Reference or Dispatch Number"),
            ("Remarks", "Text", "200", "Movement Remarks"),
            ("MovementDate", "DateTime", "-", "Movement Date"),
        ],
    ),
    (
        "Dispatches table",
        [
            ("Id-PK", "Int-AI", "9", "Dispatch ID Number"),
            ("CustomerReference", "Text", "120", "Customer or Order Reference"),
            ("TrackingNumber", "Text", "40", "Tracking Number"),
            ("RecipientName", "Text", "120", "Recipient's Full Name"),
            ("RecipientContact", "Text", "30", "Recipient's Contact Number"),
            ("DeliveryAddress", "Text", "240", "Delivery Address"),
            ("ServiceType", "Text", "40", "Delivery Service Type"),
            ("ShippingMethod", "Text", "40", "Shipping Method"),
            ("PaymentMode", "Text", "40", "Payment Mode"),
            ("CodAmount", "Decimal", "18,2", "Cash on Delivery Amount"),
            ("LastScan", "Text", "160", "Latest Scan Details"),
            ("AssignedPicker", "Text", "80", "Assigned Picker Name"),
            ("AssignedPacker", "Text", "80", "Assigned Packer Name"),
            ("Barcode", "Text", "80", "Barcode or Scan Code"),
            ("IsPickConfirmed", "Boolean", "1", "Pick Confirmation Indicator"),
            ("PickAccuracyRate", "Decimal", "5,2", "Pick Accuracy Rate"),
            ("IsPackingVerified", "Boolean", "1", "Packing Verification Indicator"),
            ("PackageWeightKg", "Decimal", "10,2", "Package Weight in Kilograms"),
            ("PackagingMaterials", "Text", "120", "Packaging Materials Used"),
            ("PackingChecklist", "Text", "240", "Packing Checklist Details"),
            ("IsLabelPrinted", "Boolean", "1", "Label Printed Indicator"),
            ("VehicleAssignment", "Text", "80", "Assigned Vehicle"),
            ("DriverAssignment", "Text", "80", "Assigned Driver"),
            ("RoutePlan", "Text", "160", "Delivery Route Plan"),
            ("DeliverySchedule", "DateTime", "-", "Scheduled Delivery Date"),
            ("DeliveryNotes", "Text", "240", "Delivery Notes"),
            ("GpsLocation", "Text", "120", "GPS Location"),
            ("CustomerNotification", "Text", "160", "Customer Notification Details"),
            ("IsDeliveryConfirmed", "Boolean", "1", "Delivery Confirmation Indicator"),
            ("HasDigitalSignature", "Boolean", "1", "Proof of Delivery Signature Indicator"),
            ("PhotoProofReference", "Text", "160", "Photo Proof Reference"),
            ("DeliveryTimestamp", "DateTime", "-", "Actual Delivery Date and Time"),
            ("CustomerConfirmation", "Text", "120", "Customer Confirmation Details"),
            ("ReturnReason", "Text", "160", "Return Reason"),
            ("HasDamagedGoods", "Boolean", "1", "Damaged Goods Indicator"),
            ("IsRestocked", "Boolean", "1", "Restocked Indicator"),
            ("DispatchCost", "Decimal", "18,2", "Dispatch Cost"),
            ("ApprovedAt", "DateTime", "-", "Approval Date"),
            ("CancelledAt", "DateTime", "-", "Cancellation Date"),
            ("IsStockReserved", "Boolean", "1", "Stock Reserved Indicator"),
            ("IsStockDeducted", "Boolean", "1", "Stock Deducted Indicator"),
            ("ItemId-FK", "Int", "9", "Item's ID Number"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("Quantity", "Int", "9", "Dispatch Quantity"),
            ("DeliveryStatus", "Text", "40", "Delivery Status"),
            ("DispatchDate", "DateTime", "-", "Dispatch Date"),
            ("EstimatedDeliveryDate", "DateTime", "-", "Estimated Delivery Date"),
        ],
    ),
    (
        "Inventory Adjustments table",
        [
            ("Id-PK", "Int-AI", "9", "Inventory Adjustment ID Number"),
            ("AdjustmentNumber", "Text", "40", "Adjustment Reference Number"),
            ("ItemId-FK", "Int", "9", "Item's ID Number"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("Type", "Text", "40", "Adjustment Type"),
            ("SystemQuantity", "Int", "9", "Current System Quantity"),
            ("PhysicalQuantity", "Int", "9", "Physical Count Quantity"),
            ("AdjustmentQuantity", "Int", "9", "Adjustment Quantity"),
            ("Reason", "Text", "200", "Reason for Adjustment"),
            ("Remarks", "Text", "500", "Adjustment Remarks"),
            ("Status", "Text", "30", "Approval Status"),
            ("CreatedBy", "Text", "80", "Name of User Who Created the Record"),
            ("ApprovedBy", "Text", "80", "Name of User Who Approved the Record"),
            ("ApprovedAt", "DateTime", "-", "Approval Date"),
            ("CreatedAt", "DateTime", "-", "Date Created"),
            ("UpdatedAt", "DateTime", "-", "Date Updated"),
            ("AdjustmentDate", "DateTime", "-", "Adjustment Date"),
            ("NewQuantity", "Int", "9", "New Quantity Value"),
        ],
    ),
    (
        "Inventory Adjustment Logs table",
        [
            ("Id-PK", "Int-AI", "9", "Inventory Adjustment Log ID Number"),
            ("AdjustmentId-FK", "Int", "9", "Inventory Adjustment ID Number"),
            ("Action", "Text", "40", "Log Action"),
            ("OldValue", "Text", "500", "Old Value"),
            ("NewValue", "Text", "500", "New Value"),
            ("UserId", "Text", "80", "User's ID or Name"),
            ("Timestamp", "DateTime", "-", "Log Date and Time"),
        ],
    ),
    (
        "Cycle Counts table",
        [
            ("Id-PK", "Int-AI", "9", "Cycle Count ID Number"),
            ("CountNumber", "Text", "40", "Cycle Count Reference Number"),
            ("Type", "Text", "30", "Cycle Count Type"),
            ("Warehouse", "Text", "80", "Warehouse Name"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("ProductCategory", "Text", "120", "Product Category"),
            ("AssignedUsers", "Text", "240", "Assigned Users"),
            ("StartDate", "DateTime", "-", "Start Date"),
            ("DueDate", "DateTime", "-", "Due Date"),
            ("Status", "Text", "30", "Cycle Count Status"),
            ("CreatedBy", "Text", "80", "Name of User Who Created the Record"),
            ("ApprovedBy", "Text", "80", "Name of User Who Approved the Record"),
            ("ApprovedAt", "DateTime", "-", "Approval Date"),
            ("PostedAt", "DateTime", "-", "Posting Date"),
            ("CreatedAt", "DateTime", "-", "Date Created"),
            ("UpdatedAt", "DateTime", "-", "Date Updated"),
        ],
    ),
    (
        "Cycle Count Items table",
        [
            ("Id-PK", "Int-AI", "9", "Cycle Count Item ID Number"),
            ("CycleCountId-FK", "Int", "9", "Cycle Count ID Number"),
            ("ItemId-FK", "Int", "9", "Item's ID Number"),
            ("StockLocationId-FK", "Int", "9", "Stock Location ID Number"),
            ("SystemQuantity", "Int", "9", "System Quantity"),
            ("PhysicalQuantity", "Int", "9", "Physical Count Quantity"),
            ("VarianceQuantity", "Int", "9", "Variance Quantity"),
            ("VarianceCategory", "Text", "30", "Variance Category"),
            ("Status", "Text", "30", "Count Status"),
            ("Remarks", "Text", "300", "Count Remarks"),
            ("CountedBy", "Text", "80", "Name of User Who Counted the Item"),
            ("CountedAt", "DateTime", "-", "Count Date and Time"),
        ],
    ),
    (
        "Cycle Count Logs table",
        [
            ("Id-PK", "Int-AI", "9", "Cycle Count Log ID Number"),
            ("CycleCountId-FK", "Int", "9", "Cycle Count ID Number"),
            ("Action", "Text", "50", "Log Action"),
            ("OldValue", "Text", "500", "Old Value"),
            ("NewValue", "Text", "500", "New Value"),
            ("UserId", "Text", "80", "User's ID or Name"),
            ("Timestamp", "DateTime", "-", "Log Date and Time"),
        ],
    ),
]


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_margins(cell, top=80, start=100, bottom=80, end=100) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_mar = tc_pr.find(qn("w:tcMar"))
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for name, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{name}"))
        if node is None:
            node = OxmlElement(f"w:{name}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_table_borders(table) -> None:
    tbl_pr = table._tbl.tblPr
    borders = tbl_pr.find(qn("w:tblBorders"))
    if borders is None:
        borders = OxmlElement("w:tblBorders")
        tbl_pr.append(borders)
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        element = borders.find(qn(f"w:{edge}"))
        if element is None:
            element = OxmlElement(f"w:{edge}")
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), "4")
        element.set(qn("w:space"), "0")
        element.set(qn("w:color"), "000000")


def mark_repeat_header(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def format_paragraph(paragraph, size=10, bold=False, align=None) -> None:
    if align is not None:
        paragraph.alignment = align
    paragraph.paragraph_format.space_after = Pt(0)
    paragraph.paragraph_format.line_spacing = 1.05
    for run in paragraph.runs:
        run.font.name = "Calibri"
        run.font.size = Pt(size)
        run.bold = bold


def setup_doc() -> Document:
    doc = Document()
    section = doc.sections[0]
    section.page_width = Inches(8.5)
    section.page_height = Inches(11)
    section.top_margin = Inches(0.7)
    section.right_margin = Inches(0.65)
    section.bottom_margin = Inches(0.7)
    section.left_margin = Inches(0.65)

    style = doc.styles["Normal"]
    style.font.name = "Calibri"
    style.font.size = Pt(10)
    style.paragraph_format.space_after = Pt(4)
    style.paragraph_format.line_spacing = 1.08
    return doc


def add_table(doc: Document, rows: TableRows) -> None:
    table = doc.add_table(rows=1, cols=4)
    table.autofit = False
    table.allow_autofit = False
    set_table_borders(table)

    headers = ["Field Names", "Datatype", "Length", "Description"]
    widths = [2.05, 1.05, 0.75, 4.0]
    header_row = table.rows[0]
    mark_repeat_header(header_row)
    for index, header in enumerate(headers):
        cell = header_row.cells[index]
        cell.width = Inches(widths[index])
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        set_cell_margins(cell)
        set_cell_shading(cell, "D9EAF7")
        paragraph = cell.paragraphs[0]
        paragraph.text = header
        format_paragraph(paragraph, size=10, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER)

    for field_name, datatype, length, description in rows:
        row = table.add_row()
        values = [field_name, datatype, length, description]
        for index, value in enumerate(values):
            cell = row.cells[index]
            cell.width = Inches(widths[index])
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            set_cell_margins(cell)
            paragraph = cell.paragraphs[0]
            paragraph.text = value
            align = WD_ALIGN_PARAGRAPH.CENTER if index in (1, 2) else WD_ALIGN_PARAGRAPH.LEFT
            format_paragraph(paragraph, size=9, align=align)


def build_docx() -> None:
    doc = setup_doc()

    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = title.add_run("Redondo MVC Warehouse Inventory Management System")
    run.bold = True
    run.font.name = "Calibri"
    run.font.size = Pt(14)

    subtitle = doc.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = subtitle.add_run("Data Dictionary")
    run.bold = True
    run.font.name = "Calibri"
    run.font.size = Pt(12)

    doc.add_paragraph()

    for table_index, (table_name, rows) in enumerate(TABLES):
        heading = doc.add_paragraph()
        heading.paragraph_format.space_before = Pt(8 if table_index else 0)
        heading.paragraph_format.space_after = Pt(2)
        run = heading.add_run(table_name)
        run.bold = True
        run.font.name = "Calibri"
        run.font.size = Pt(11)

        add_table(doc, rows)

    OUTPUT.unlink(missing_ok=True)
    doc.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    build_docx()
