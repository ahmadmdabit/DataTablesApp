using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Exporters;

/// <summary>
/// Exports DataTable to XML format using XmlWriter.
/// </summary>
public class XmlExporter
{
    /// <summary>
    /// Exports a DataTable to an XML file asynchronously.
    /// </summary>
    public async Task ExportAsync(
        DataTable data,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        var settings = new XmlWriterSettings
        {
            Async = true,
            Indent = true,
            IndentChars = "  "
        };
        
        await using var stream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true
        );
        
        await using var writer = XmlWriter.Create(stream, settings);
        
        await writer.WriteStartDocumentAsync();
        await writer.WriteStartElementAsync(null, "table", null);
        
        // Write header row
        await writer.WriteStartElementAsync(null, "row", null);
        
        foreach (var column in data.Columns)
        {
            await writer.WriteElementStringAsync(null, "cell", null, column.Name);
        }
        
        await writer.WriteEndElementAsync();
        
        // Write data rows
        foreach (var row in data.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            await writer.WriteStartElementAsync(null, "row", null);
            
            foreach (var cell in row.Cells)
            {
                var typeAttr = cell.Type switch
                {
                    CellType.Integer => "integer",
                    CellType.Decimal => "decimal",
                    CellType.Boolean => "boolean",
                    CellType.DateTime => "datetime",
                    _ => "string"
                };
                
                await writer.WriteStartElementAsync(null, "cell", null);
                await writer.WriteAttributeStringAsync(null, "type", null, typeAttr);
                
                if (cell.Value != null)
                {
                    await writer.WriteStringAsync(cell.Value.ToString() ?? "");
                }
                
                await writer.WriteEndElementAsync();
            }
            
            await writer.WriteEndElementAsync();
        }
        
        await writer.WriteEndElementAsync();
        await writer.WriteEndDocumentAsync();
        await writer.FlushAsync();
    }
}
