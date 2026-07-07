from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Source_Code_Screenshots.docx"

SECTIONS = [
    {
        "title": "Figure 1. Dashboard Source Code",
        "image": ROOT / "artifacts" / "code-screenshots" / "dashboard-controller-code.png",
        "source": "Controllers/HomeController.cs",
        "note": "This code loads dashboard data, applies date filters, calculates inventory totals, low-stock count, pending dispatch count, inventory value, category summaries, and recent stock movement records.",
    },
    {
        "title": "Figure 2. Reports Source Code",
        "image": ROOT / "artifacts" / "code-screenshots" / "reports-controller-code.png",
        "source": "Controllers/ReportsController.cs",
        "note": "This code handles the Reports page by filtering low-stock items, searching stock movement records, applying report date ranges, and paginating report lists.",
    },
    {
        "title": "Figure 3. Stock Location Management Source Code",
        "image": ROOT / "artifacts" / "code-screenshots" / "locations-controller-code.png",
        "source": "Controllers/LocationsController.cs",
        "note": "This code controls the Stock Location Management module, including protected access, search, pagination, create, edit, details, and delete operations.",
    },
    {
        "title": "Figure 4. Pagination Algorithm Source Code",
        "image": ROOT / "artifacts" / "code-screenshots" / "pagination-algorithm-code.png",
        "source": "Models/PaginatedList.cs",
        "note": "This shared algorithm counts records, calculates total pages, clamps invalid page numbers, and uses Skip and Take to return only the records needed for the current page.",
    },
]


def configure_document(doc: Document) -> None:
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

    h1 = doc.styles["Heading 1"]
    h1.font.name = "Calibri"
    h1.font.size = Pt(16)
    h1.font.color.rgb = RGBColor.from_string("2E74B5")
    h1.paragraph_format.space_before = Pt(16)
    h1.paragraph_format.space_after = Pt(8)
    h1.paragraph_format.keep_with_next = True


def add_title(doc: Document) -> None:
    title = doc.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.paragraph_format.space_after = Pt(3)
    run = title.add_run("Source Code Screenshots")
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

    intro = doc.add_paragraph(
        "This document contains screenshots of the source code used for the documented prototype screens and algorithms."
    )
    intro.paragraph_format.line_spacing = 1.10


def add_section(doc: Document, section: dict, first: bool) -> None:
    if not first:
        doc.add_page_break()

    doc.add_heading(section["title"], level=1)

    source = doc.add_paragraph()
    source.paragraph_format.space_after = Pt(4)
    label = source.add_run("Source file: ")
    label.bold = True
    label.font.name = "Calibri"
    label.font.size = Pt(10)
    value = source.add_run(section["source"])
    value.font.name = "Calibri"
    value.font.size = Pt(10)

    image_para = doc.add_paragraph()
    image_para.alignment = WD_ALIGN_PARAGRAPH.CENTER
    image_para.paragraph_format.keep_with_next = True
    image_para.add_run().add_picture(str(section["image"]), width=Inches(6.35))

    caption = doc.add_paragraph()
    caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
    caption.paragraph_format.space_after = Pt(8)
    cap = caption.add_run(section["title"])
    cap.italic = True
    cap.font.name = "Calibri"
    cap.font.size = Pt(9)
    cap.font.color.rgb = RGBColor.from_string("555555")

    note = doc.add_paragraph()
    note.paragraph_format.line_spacing = 1.10
    note.paragraph_format.space_after = Pt(6)
    note_label = note.add_run("Description: ")
    note_label.bold = True
    note_label.font.name = "Calibri"
    note_label.font.size = Pt(10)
    note_text = note.add_run(section["note"])
    note_text.font.name = "Calibri"
    note_text.font.size = Pt(10)


def main() -> None:
    doc = Document()
    configure_document(doc)
    add_title(doc)

    for index, section in enumerate(SECTIONS):
        add_section(doc, section, first=index == 0)

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
