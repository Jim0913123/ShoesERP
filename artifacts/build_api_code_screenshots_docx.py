from pathlib import Path

from PIL import Image
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "API_Code_Screenshots.docx"
CHUNK_DIR = ROOT / "artifacts" / "api-code-docx-chunks"
CHUNK_DIR.mkdir(parents=True, exist_ok=True)

SECTIONS = [
    {
        "title": "Figure 1. API / Framework Setup Code",
        "image": ROOT / "artifacts" / "api-code-screenshots" / "program-services-api-setup.png",
        "source": "Program.cs",
        "description": "Shows ASP.NET Core service setup, SQL Server EF Core configuration, cookie authentication, authorization policies, MVC setup, and request pipeline middleware.",
    },
    {
        "title": "Figure 2. Warehouse Tracking API Endpoints",
        "image": ROOT / "artifacts" / "api-code-screenshots" / "warehouse-tracking-api-endpoints.png",
        "source": "Controllers/Api/WarehouseTrackingApiController.cs",
        "description": "Shows the Web API route, authorization policy, summary endpoint, item list endpoint, and item detail endpoint.",
    },
    {
        "title": "Figure 3. Warehouse Tracking Locations and Movements API",
        "image": ROOT / "artifacts" / "api-code-screenshots" / "warehouse-tracking-api-locations-movements.png",
        "source": "Controllers/Api/WarehouseTrackingApiController.cs",
        "description": "Shows API logic for location capacity, utilization calculation, item location data, and movement history with misplaced-stock filtering.",
    },
    {
        "title": "Figure 4. Date Filtering Algorithm Code",
        "image": ROOT / "artifacts" / "api-code-screenshots" / "date-filter-algorithm-code.png",
        "source": "Models/DateFilterViewModel.cs",
        "description": "Shows the algorithm that converts quick date filters and custom date ranges into query predicates.",
    },
    {
        "title": "Figure 5. Role and Warehouse Access Filtering Code",
        "image": ROOT / "artifacts" / "api-code-screenshots" / "warehouse-access-api-policy-code.png",
        "source": "Security/WarehouseAccess.cs",
        "description": "Shows role checks and warehouse-scope query filtering used to control access to location, movement, dispatch, adjustment, and cycle count records.",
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
    run = title.add_run("API Code Screenshots")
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
        "This document contains image screenshots of the API, framework setup, and algorithm source code used in the prototype."
    )


def split_image_for_pages(image_path: Path, slug: str) -> list[Path]:
    image = Image.open(image_path)
    width, height = image.size
    # A 6.35 in wide picture should stay within roughly 7.7 in of page height.
    max_chunk_height = int(width * (7.7 / 6.35))
    if height <= max_chunk_height:
        return [image_path]

    chunks = []
    top = 0
    index = 1
    while top < height:
        bottom = min(top + max_chunk_height, height)
        chunk = image.crop((0, top, width, bottom))
        out = CHUNK_DIR / f"{slug}-part-{index}.png"
        chunk.save(out)
        chunks.append(out)
        top = bottom
        index += 1
    return chunks


def add_run_text(paragraph, text: str, bold=False, size=10, color=None):
    run = paragraph.add_run(text)
    run.bold = bold
    run.font.name = "Calibri"
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = RGBColor.from_string(color)
    return run


def add_section(doc: Document, section: dict, first: bool, number: int) -> None:
    if not first:
        doc.add_page_break()

    doc.add_heading(section["title"], level=1)
    source = doc.add_paragraph()
    add_run_text(source, "Source file: ", bold=True, size=10)
    add_run_text(source, section["source"], size=10)

    desc = doc.add_paragraph()
    add_run_text(desc, "Description: ", bold=True, size=10)
    add_run_text(desc, section["description"], size=10)

    chunks = split_image_for_pages(section["image"], f"figure-{number}")
    for idx, chunk in enumerate(chunks, 1):
        if idx > 1:
            doc.add_page_break()
            cont = doc.add_paragraph()
            add_run_text(cont, f"{section['title']} continued, part {idx}", bold=True, size=11, color="2E74B5")

        image_para = doc.add_paragraph()
        image_para.alignment = WD_ALIGN_PARAGRAPH.CENTER
        image_para.add_run().add_picture(str(chunk), width=Inches(6.35))

        caption = doc.add_paragraph()
        caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
        caption.paragraph_format.space_after = Pt(8)
        suffix = f" Part {idx} of {len(chunks)}" if len(chunks) > 1 else ""
        cap = caption.add_run(f"{section['title']}{suffix}")
        cap.italic = True
        cap.font.name = "Calibri"
        cap.font.size = Pt(9)
        cap.font.color.rgb = RGBColor.from_string("555555")


def main() -> None:
    doc = Document()
    configure_document(doc)
    add_title(doc)

    for index, section in enumerate(SECTIONS, 1):
        add_section(doc, section, first=index == 1, number=index)

    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
