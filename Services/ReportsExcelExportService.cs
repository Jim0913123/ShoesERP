using System.IO.Compression;
using System.Security;
using System.Text;
using System.Xml;
using RedondoMvcapp.Models;

namespace RedondoMvcapp.Services;

public sealed class ReportsExcelExportService
{
    public async Task<MemoryStream> BuildWorkbookAsync(
        IReadOnlyList<Item> items,
        IAsyncEnumerable<Item> lowStockItems,
        IReadOnlyList<Supplier> suppliers,
        IAsyncEnumerable<StockMovement> movements,
        IAsyncEnumerable<Dispatch> dispatches,
        CancellationToken cancellationToken = default)
    {
        var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            await WriteTextEntryAsync(archive, "[Content_Types].xml", BuildContentTypesXml(5), cancellationToken);
            await WriteTextEntryAsync(archive, "_rels/.rels", BuildRootRelationshipsXml(), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelationshipsXml(5), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/workbook.xml", BuildWorkbookXml(
                ["Stock", "Low Stock", "Suppliers", "Stock Movements", "Dispatches"]), cancellationToken);
            await WriteTextEntryAsync(archive, "xl/styles.xml", BuildStylesXml(), cancellationToken);

            await WriteWorksheetAsync(archive, 1,
                ["Item ID", "Name", "SKU", "Brand", "Category", "Quantity", "Reorder Level", "Price", "Inventory Value", "Status"],
                items.Select(item => new[]
                {
                    item.Id.ToString(),
                    item.Name,
                    item.SKU,
                    item.Brand,
                    item.Category,
                    item.Quantity.ToString(),
                    item.ReorderLevel.ToString(),
                    item.Price.ToString("0.00"),
                    (item.Price * item.Quantity).ToString("0.00"),
                    item.Status
                }).ToAsyncEnumerable(),
                cancellationToken);

            await WriteWorksheetAsync(archive, 2,
                ["Item ID", "Name", "SKU", "Brand", "Category", "Quantity", "Reorder Level", "Shortage"],
                lowStockItems.Select(item => new[]
                {
                    item.Id.ToString(),
                    item.Name,
                    item.SKU,
                    item.Brand,
                    item.Category,
                    item.Quantity.ToString(),
                    item.ReorderLevel.ToString(),
                    Math.Max(0, item.ReorderLevel - item.Quantity).ToString()
                }),
                cancellationToken);

            await WriteWorksheetAsync(archive, 3,
                ["Supplier ID", "Name", "Contact Person", "Email", "Phone", "Address"],
                suppliers.Select(supplier => new[]
                {
                    supplier.Id.ToString(),
                    supplier.Name,
                    supplier.ContactPerson,
                    supplier.Email,
                    supplier.Phone,
                    supplier.Address
                }).ToAsyncEnumerable(),
                cancellationToken);

            await WriteWorksheetAsync(archive, 4,
                ["Movement ID", "Date & Time", "Item", "SKU", "Type", "Quantity", "Reference", "Warehouse Location", "Moved By", "Remarks"],
                movements.Select(movement => new[]
                {
                    movement.Id.ToString(),
                    movement.MovementDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                    movement.Item?.Name ?? string.Empty,
                    movement.Item?.SKU ?? string.Empty,
                    movement.Type,
                    movement.Quantity.ToString(),
                    movement.Reference ?? string.Empty,
                    movement.StockLocation?.FullName ?? string.Empty,
                    movement.MovedBy ?? string.Empty,
                    movement.Remarks ?? string.Empty
                }),
                cancellationToken);

            await WriteWorksheetAsync(archive, 5,
                ["Dispatch ID", "Date & Time", "Customer Reference", "Tracking Number", "Item", "SKU", "Quantity", "Warehouse Location", "Recipient", "Status"],
                dispatches.Select(dispatch => new[]
                {
                    dispatch.Id.ToString(),
                    dispatch.DispatchDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                    dispatch.CustomerReference,
                    dispatch.TrackingNumber ?? string.Empty,
                    dispatch.Item?.Name ?? string.Empty,
                    dispatch.Item?.SKU ?? string.Empty,
                    dispatch.Quantity.ToString(),
                    dispatch.StockLocation?.FullName ?? string.Empty,
                    dispatch.RecipientName ?? string.Empty,
                    dispatch.DeliveryStatus
                }),
                cancellationToken);
        }

        output.Position = 0;
        return output;
    }

    private static async Task WriteWorksheetAsync(
        ZipArchive archive,
        int sheetIndex,
        IReadOnlyList<string> headers,
        IAsyncEnumerable<string[]> rows,
        CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry($"xl/worksheets/sheet{sheetIndex}.xml", CompressionLevel.Fastest);
        await using var stream = entry.Open();
        await using var writer = XmlWriter.Create(stream, new XmlWriterSettings
        {
            Async = true,
            Encoding = new UTF8Encoding(false),
            CloseOutput = false
        });

        await writer.WriteStartDocumentAsync();
        await writer.WriteStartElementAsync(null, "worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        await writer.WriteStartElementAsync(null, "sheetData", null);
        await WriteRowAsync(writer, 1, headers, styleIndex: 1);

        var rowIndex = 2;
        await foreach (var row in rows.WithCancellation(cancellationToken))
        {
            await WriteRowAsync(writer, rowIndex++, row, styleIndex: 0);
        }

        await writer.WriteEndElementAsync();
        await writer.WriteStartElementAsync(null, "autoFilter", null);
        await writer.WriteAttributeStringAsync(null, "ref", null, $"A1:{GetColumnName(headers.Count)}{Math.Max(1, rowIndex - 1)}");
        await writer.WriteEndElementAsync();
        await writer.WriteEndElementAsync();
        await writer.WriteEndDocumentAsync();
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

    private static async Task WriteTextEntryAsync(ZipArchive archive, string name, string content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
        await using var stream = entry.Open();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteAsync(content.AsMemory(), cancellationToken);
    }

    private static string BuildContentTypesXml(int sheetCount)
    {
        var overrides = new StringBuilder();
        for (var index = 1; index <= sheetCount; index++)
        {
            overrides.AppendLine($"""  <Override PartName="/xl/worksheets/sheet{index}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""");
        }

        return $$"""
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
            {{overrides}}  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
            </Types>
            """;
    }

    private static string BuildRootRelationshipsXml() => """
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
        </Relationships>
        """;

    private static string BuildWorkbookRelationshipsXml(int sheetCount)
    {
        var relationships = new StringBuilder();
        for (var index = 1; index <= sheetCount; index++)
        {
            relationships.AppendLine($"""  <Relationship Id="rId{index}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{index}.xml"/>""");
        }

        relationships.AppendLine($"""  <Relationship Id="rId{sheetCount + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>""");

        return $$"""
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
            {{relationships}}</Relationships>
            """;
    }

    private static string BuildWorkbookXml(IReadOnlyList<string> sheetNames)
    {
        var sheets = new StringBuilder();
        for (var index = 0; index < sheetNames.Count; index++)
        {
            sheets.AppendLine($"""    <sheet name="{SecurityElement.Escape(sheetNames[index])}" sheetId="{index + 1}" r:id="rId{index + 1}"/>""");
        }

        return $$"""
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets>
            {{sheets}}  </sheets>
            </workbook>
            """;
    }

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

file static class ReportsExcelExportEnumerableExtensions
{
    public static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(this IEnumerable<T> source)
    {
        foreach (var item in source)
        {
            yield return item;
            await Task.Yield();
        }
    }
}
