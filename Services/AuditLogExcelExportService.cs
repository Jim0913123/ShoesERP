using System.IO.Compression;
using System.Text;
using System.Xml;
using RedondoMvcapp.Models;

namespace RedondoMvcapp.Services;

public sealed class AuditLogExcelExportService
{
    private static readonly string[] Headers =
    [
        "Log ID",
        "Date & Time",
        "User Name",
        "User Role",
        "Warehouse",
        "Action/Activity",
        "Module",
        "Description",
        "IP Address",
        "Device/Browser"
    ];

    public async Task<MemoryStream> BuildWorkbookAsync(IAsyncEnumerable<AuditLog> auditLogs, CancellationToken cancellationToken = default)
    {
        var output = new MemoryStream();

        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            await WriteTextEntryAsync(archive, "[Content_Types].xml", BuildContentTypesXml(), cancellationToken);
            await WriteTextEntryAsync(archive, "_rels/.rels", BuildRootRelationshipsXml(), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelationshipsXml(), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/workbook.xml", BuildWorkbookXml(), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/styles.xml", BuildStylesXml(), cancellationToken);
            await WriteWorksheetAsync(archive, auditLogs, cancellationToken);
        }

        output.Position = 0;
        return output;
    }

    private static async Task WriteWorksheetAsync(ZipArchive archive, IAsyncEnumerable<AuditLog> auditLogs, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
        await using var stream = entry.Open();
        await using var writer = XmlWriter.Create(stream, new XmlWriterSettings
        {
            Async = true,
            Encoding = new UTF8Encoding(false),
            CloseOutput = false
        });

        await writer.WriteStartDocumentAsync();
        await writer.WriteStartElementAsync(null, "worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        await writer.WriteStartElementAsync(null, "cols", null);
        WriteColumn(writer, 1, 1, 12);
        WriteColumn(writer, 2, 2, 22);
        WriteColumn(writer, 3, 4, 20);
        WriteColumn(writer, 5, 7, 18);
        WriteColumn(writer, 8, 8, 72);
        WriteColumn(writer, 9, 9, 18);
        WriteColumn(writer, 10, 10, 36);
        await writer.WriteEndElementAsync();

        await writer.WriteStartElementAsync(null, "sheetData", null);
        await WriteRowAsync(writer, 1, Headers, styleIndex: 1);

        var rowIndex = 2;
        await foreach (var log in auditLogs.WithCancellation(cancellationToken))
        {
            var values = new[]
            {
                log.Id.ToString(),
                log.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                log.UserName ?? string.Empty,
                log.UserRole ?? string.Empty,
                log.Warehouse ?? string.Empty,
                log.ActionType,
                log.Module,
                BuildDescription(log),
                log.IpAddress ?? string.Empty,
                log.DeviceBrowser ?? string.Empty
            };

            await WriteRowAsync(writer, rowIndex++, values, styleIndex: 0);
        }

        await writer.WriteEndElementAsync();
        await writer.WriteStartElementAsync(null, "autoFilter", null);
        await writer.WriteAttributeStringAsync(null, "ref", null, $"A1:J{Math.Max(1, rowIndex - 1)}");
        await writer.WriteEndElementAsync();
        await writer.WriteStartElementAsync(null, "pageMargins", null);
        await writer.WriteAttributeStringAsync(null, "left", null, "0.7");
        await writer.WriteAttributeStringAsync(null, "right", null, "0.7");
        await writer.WriteAttributeStringAsync(null, "top", null, "0.75");
        await writer.WriteAttributeStringAsync(null, "bottom", null, "0.75");
        await writer.WriteAttributeStringAsync(null, "header", null, "0.3");
        await writer.WriteAttributeStringAsync(null, "footer", null, "0.3");
        await writer.WriteEndElementAsync();
        await writer.WriteEndElementAsync();
        await writer.WriteEndDocumentAsync();
    }

    private static void WriteColumn(XmlWriter writer, int min, int max, double width)
    {
        writer.WriteStartElement("col");
        writer.WriteAttributeString("min", min.ToString());
        writer.WriteAttributeString("max", max.ToString());
        writer.WriteAttributeString("width", width.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        writer.WriteAttributeString("customWidth", "1");
        writer.WriteEndElement();
    }

    private static async Task WriteRowAsync(XmlWriter writer, int rowIndex, IReadOnlyList<string> values, int styleIndex)
    {
        await writer.WriteStartElementAsync(null, "row", null);
        await writer.WriteAttributeStringAsync(null, "r", null, rowIndex.ToString());

        for (var index = 0; index < values.Count; index++)
        {
            await writer.WriteStartElementAsync(null, "c", null);
            await writer.WriteAttributeStringAsync(null, "r", null, $"{GetColumnName(index + 1)}{rowIndex}");
            await writer.WriteAttributeStringAsync(null, "t", null, "inlineStr");
            if (styleIndex > 0)
            {
                await writer.WriteAttributeStringAsync(null, "s", null, styleIndex.ToString());
            }

            await writer.WriteStartElementAsync(null, "is", null);
            await writer.WriteStartElementAsync(null, "t", null);
            await writer.WriteStringAsync(values[index]);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
        }

        await writer.WriteEndElementAsync();
    }

    private static string GetColumnName(int columnNumber)
    {
        var name = string.Empty;
        while (columnNumber > 0)
        {
            columnNumber--;
            name = (char)('A' + columnNumber % 26) + name;
            columnNumber /= 26;
        }

        return name;
    }

    private static string BuildDescription(AuditLog log)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(log.RecordId))
        {
            parts.Add($"Record ID: {log.RecordId}");
        }

        if (!string.IsNullOrWhiteSpace(log.OldValue))
        {
            parts.Add($"Old Value: {log.OldValue}");
        }

        if (!string.IsNullOrWhiteSpace(log.NewValue))
        {
            parts.Add($"New Value: {log.NewValue}");
        }

        return parts.Count == 0 ? string.Empty : string.Join(Environment.NewLine, parts);
    }

    private static async Task WriteTextEntryAsync(ZipArchive archive, string name, string content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
        await using var stream = entry.Open();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteAsync(content.AsMemory(), cancellationToken);
    }

    private static string BuildContentTypesXml() => """
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
          <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
          <Default Extension="xml" ContentType="application/xml"/>
          <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
          <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
          <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
        </Types>
        """;

    private static string BuildRootRelationshipsXml() => """
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
        </Relationships>
        """;

    private static string BuildWorkbookRelationshipsXml() => """
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
        </Relationships>
        """;

    private static string BuildWorkbookXml() => """
        <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
          <sheets>
            <sheet name="Audit Logs" sheetId="1" r:id="rId1"/>
          </sheets>
        </workbook>
        """;

    private static string BuildStylesXml() => """
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <fonts count="2">
            <font><sz val="11"/><name val="Calibri"/></font>
            <font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font>
          </fonts>
          <fills count="3">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF166534"/><bgColor indexed="64"/></patternFill></fill>
          </fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="2">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment vertical="center"/></xf>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
          <dxfs count="0"/>
          <tableStyles count="0" defaultTableStyle="TableStyleMedium2" defaultPivotStyle="PivotStyleLight16"/>
        </styleSheet>
        """;
}
