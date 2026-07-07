from __future__ import annotations

import re
from datetime import datetime
from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "DataDictionary.md"
OUTPUT = ROOT / "DataDictionary.docx"


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_margins(cell, top=80, start=120, bottom=80, end=120) -> None:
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
        tag = qn(f"w:{edge}")
        element = borders.find(tag)
        if element is None:
            element = OxmlElement(f"w:{edge}")
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), "4")
        element.set(qn("w:space"), "0")
        element.set(qn("w:color"), "B8C4D4" if edge in ("top", "left", "bottom", "right") else "D8DEE8")


def mark_repeat_header(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def set_keep_with_next(paragraph) -> None:
    p_pr = paragraph._p.get_or_add_pPr()
    keep = p_pr.find(qn("w:keepNext"))
    if keep is None:
        p_pr.append(OxmlElement("w:keepNext"))


def set_paragraph_style(paragraph, *, font_size: int | None = None, color: str | None = None, bold: bool | None = None) -> None:
    for run in paragraph.runs:
        if font_size is not None:
            run.font.size = Pt(font_size)
        if color is not None:
            run.font.color.rgb = RGBColor.from_string(color)
        if bold is not None:
            run.bold = bold


def add_inline_text(paragraph, text: str, font_size: int | None = None) -> None:
    parts = re.split(r"(`[^`]+`)", text)
    for part in parts:
        if not part:
            continue
        if part.startswith("`") and part.endswith("`"):
            run = paragraph.add_run(part[1:-1])
            run.font.name = "Consolas"
            run.font.size = Pt(9 if font_size is None else font_size)
            run.font.color.rgb = RGBColor(122, 62, 0)
        else:
            run = paragraph.add_run(part)
            if font_size is not None:
                run.font.size = Pt(font_size)


def add_paragraph(doc: Document, text: str, style: str | None = None):
    paragraph = doc.add_paragraph(style=style)
    add_inline_text(paragraph, text)
    return paragraph


def parse_markdown_table(lines: list[str], start: int) -> tuple[list[list[str]], int]:
    rows: list[list[str]] = []
    i = start
    while i < len(lines) and lines[i].strip().startswith("|"):
        cells = [cell.strip() for cell in lines[i].strip().strip("|").split("|")]
        if not all(re.fullmatch(r":?-{3,}:?", cell) for cell in cells):
            rows.append(cells)
        i += 1
    return rows, i


def column_widths(col_count: int, header: list[str]) -> list[float]:
    if col_count == 2:
        return [1.7, 4.8]
    if col_count == 3:
        return [1.35, 1.95, 3.2]
    if col_count == 4:
        return [1.3, 1.2, 1.75, 2.25]
    if col_count == 5:
        labels = [h.lower() for h in header]
        if labels == ["field", "type", "required", "constraints / defaults", "description"]:
            return [1.18, 0.88, 0.65, 1.92, 1.87]
        return [1.3, 1.05, 1.0, 1.55, 1.6]
    return [6.5 / col_count for _ in range(col_count)]


def add_table(doc: Document, rows: list[list[str]]) -> None:
    if not rows:
        return

    col_count = max(len(row) for row in rows)
    normalized = [row + [""] * (col_count - len(row)) for row in rows]
    widths = column_widths(col_count, normalized[0])

    table = doc.add_table(rows=len(normalized), cols=col_count)
    table.autofit = False
    table.allow_autofit = False
    set_table_borders(table)

    for row_index, row in enumerate(normalized):
        if row_index == 0:
            mark_repeat_header(table.rows[row_index])
        for col_index, text in enumerate(row):
            cell = table.cell(row_index, col_index)
            cell.width = Inches(widths[col_index])
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            set_cell_margins(cell)
            if row_index == 0:
                set_cell_shading(cell, "E8EEF5")

            paragraph = cell.paragraphs[0]
            paragraph.paragraph_format.space_after = Pt(0)
            add_inline_text(paragraph, text, font_size=8)
            set_paragraph_style(
                paragraph,
                font_size=8,
                color="0B2545" if row_index == 0 else "222222",
                bold=True if row_index == 0 else None,
            )

    spacer = doc.add_paragraph()
    spacer.paragraph_format.space_after = Pt(4)


def collect_headings(markdown: str) -> list[tuple[int, str]]:
    headings: list[tuple[int, str]] = []
    for line in markdown.splitlines():
        if line.startswith("## "):
            headings.append((1, line[3:].strip()))
        elif line.startswith("### "):
            headings.append((2, line[4:].strip()))
    return headings


def setup_document() -> Document:
    doc = Document()
    section = doc.sections[0]
    section.page_width = Inches(8.5)
    section.page_height = Inches(11)
    section.top_margin = Inches(1)
    section.right_margin = Inches(1)
    section.bottom_margin = Inches(1)
    section.left_margin = Inches(1)
    section.header_distance = Inches(0.492)
    section.footer_distance = Inches(0.492)

    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(11)
    normal.font.color.rgb = RGBColor(34, 34, 34)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.25

    title = styles["Title"]
    title.font.name = "Calibri Light"
    title.font.size = Pt(24)
    title.font.color.rgb = RGBColor(11, 37, 69)
    title.paragraph_format.space_after = Pt(9)

    subtitle = styles["Subtitle"]
    subtitle.font.name = "Calibri"
    subtitle.font.size = Pt(12)
    subtitle.font.color.rgb = RGBColor(85, 85, 85)
    subtitle.paragraph_format.space_after = Pt(12)

    heading1 = styles["Heading 1"]
    heading1.font.name = "Calibri"
    heading1.font.size = Pt(16)
    heading1.font.bold = True
    heading1.font.color.rgb = RGBColor(46, 116, 181)
    heading1.paragraph_format.space_before = Pt(18)
    heading1.paragraph_format.space_after = Pt(10)

    heading2 = styles["Heading 2"]
    heading2.font.name = "Calibri"
    heading2.font.size = Pt(13)
    heading2.font.bold = True
    heading2.font.color.rgb = RGBColor(46, 116, 181)
    heading2.paragraph_format.space_before = Pt(14)
    heading2.paragraph_format.space_after = Pt(7)

    return doc


def add_cover(doc: Document, headings: list[tuple[int, str]]) -> None:
    doc.add_paragraph("Redondo MVC App Data Dictionary", style="Title")
    doc.add_paragraph(
        "Full project data dictionary for database entities, view models, API contracts, roles, policies, and seed data.",
        style="Subtitle",
    )
    doc.add_paragraph(f"Generated from DataDictionary.md on {datetime.now():%B %d, %Y}.")
    doc.add_paragraph("Contents", style="Heading 1")
    for level, text in headings:
        paragraph = doc.add_paragraph(style="List Bullet" if level == 1 else None)
        if level == 2:
            paragraph.paragraph_format.left_indent = Inches(0.35)
        add_inline_text(paragraph, text)
    doc.add_page_break()


def build_docx() -> None:
    markdown = SOURCE.read_text(encoding="utf-8")
    lines = markdown.splitlines()
    doc = setup_document()
    add_cover(doc, collect_headings(markdown))

    i = 0
    skipped_title = False
    while i < len(lines):
        stripped = lines[i].strip()
        if not stripped:
            i += 1
            continue

        if stripped.startswith("|"):
            rows, i = parse_markdown_table(lines, i)
            add_table(doc, rows)
            continue

        if stripped.startswith("# "):
            if not skipped_title:
                skipped_title = True
            else:
                doc.add_paragraph(stripped[2:].strip(), style="Title")
            i += 1
            continue

        if stripped.startswith("## "):
            paragraph = doc.add_paragraph(stripped[3:].strip(), style="Heading 1")
            set_keep_with_next(paragraph)
            i += 1
            continue

        if stripped.startswith("### "):
            paragraph = doc.add_paragraph(stripped[4:].strip(), style="Heading 2")
            set_keep_with_next(paragraph)
            i += 1
            continue

        if stripped.startswith("- "):
            add_paragraph(doc, stripped[2:].strip(), style="List Bullet")
            i += 1
            continue

        add_paragraph(doc, stripped)
        i += 1

    OUTPUT.unlink(missing_ok=True)
    doc.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    build_docx()
