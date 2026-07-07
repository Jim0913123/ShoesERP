from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Security_Features_Pictures.docx"

SECTIONS = [
    {
        "title": "Figure 1. Security Features Overview",
        "image": ROOT / "artifacts" / "security-feature-pictures" / "security-features-overview.png",
        "description": "Summary of the main security features used in the Chupatos Warehouse ERP prototype.",
    },
    {
        "title": "Figure 2. Security Policy Matrix",
        "image": ROOT / "artifacts" / "security-feature-pictures" / "security-policy-matrix.png",
        "description": "Role-based authorization policies and the roles allowed to access each protected feature.",
    },
    {
        "title": "Figure 3. Security Process Flow",
        "image": ROOT / "artifacts" / "security-feature-pictures" / "security-process-flow.png",
        "description": "Step-by-step flow of authentication, authorization, warehouse filtering, and audit logging.",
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
    run = title.add_run("Security Features Pictures")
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
        "This document contains picture versions of the security features section for insertion into the project documentation."
    )


def add_section(doc: Document, section: dict, first: bool) -> None:
    if not first:
        doc.add_page_break()

    doc.add_heading(section["title"], level=1)

    desc = doc.add_paragraph()
    label = desc.add_run("Description: ")
    label.bold = True
    label.font.name = "Calibri"
    label.font.size = Pt(10)
    text = desc.add_run(section["description"])
    text.font.name = "Calibri"
    text.font.size = Pt(10)

    image_para = doc.add_paragraph()
    image_para.alignment = WD_ALIGN_PARAGRAPH.CENTER
    image_para.add_run().add_picture(str(section["image"]), width=Inches(6.35))

    caption = doc.add_paragraph()
    caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
    caption.paragraph_format.space_after = Pt(8)
    cap = caption.add_run(section["title"])
    cap.italic = True
    cap.font.name = "Calibri"
    cap.font.size = Pt(9)
    cap.font.color.rgb = RGBColor.from_string("555555")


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
