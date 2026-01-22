using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Exporters;

/// <summary>
/// Exports DataTable to JSON format using System.Text.Json.
/// Writes array of objects format for compatibility.
/// </summary>
public class JsonExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    
    /// <summary>
    /// Exports a DataTable to a JSON file asynchronously.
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
        
        // Convert DataTable to list of dictionaries for JSON serialization
        var rows = new List<Dictionary<string, object?>>();
        
        foreach (var row in data.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var rowDict = new Dictionary<string, object?>();
            
            for (int i = 0; i < row.Cells.Length && i < data.Columns.Length; i++)
            {
                var columnName = data.Columns[i].Name;
                var cellValue = row.Cells[i].Value;
                rowDict[columnName] = cellValue;
            }
            
            rows.Add(rowDict);
        }
        
        // Serialize to JSON
        await JsonSerializer.SerializeAsync(
            stream,
            rows,
            JsonOptions,
            cancellationToken
        );
    }
}
