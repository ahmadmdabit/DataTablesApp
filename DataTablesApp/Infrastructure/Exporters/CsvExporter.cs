using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Exporters;

/// <summary>
/// Exports DataTable to CSV format with proper escaping.
/// Uses async StreamWriter for non-blocking I/O.
/// </summary>
public class CsvExporter
{
    /// <summary>
    /// Exports a DataTable to a CSV file asynchronously.
    /// </summary>
    public async Task ExportAsync(
        DataTable data,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true
        );
        
        await using var writer = new StreamWriter(stream);
        
        // Write header
        var headerValues = data.Columns.Select(c => EscapeCsvField(c.Name));
        var headerLine = string.Join(",", headerValues);
        await writer.WriteLineAsync(headerLine.AsMemory(), cancellationToken);
        
        // Write rows
        foreach (var row in data.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var values = row.Cells.Select(c => EscapeCsvField(c.Value?.ToString() ?? ""));
            var line = string.Join(",", values);
            await writer.WriteLineAsync(line.AsMemory(), cancellationToken);
        }
    }
    
    /// <summary>
    /// Escapes a CSV field by wrapping in quotes and doubling internal quotes.
    /// </summary>
    private string EscapeCsvField(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }
        
        // If field contains comma, quote, or newline, wrap in quotes and escape internal quotes
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            var escaped = value.Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }
        
        return value;
    }
}
