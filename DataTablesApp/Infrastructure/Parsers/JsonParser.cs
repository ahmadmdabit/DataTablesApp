using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Parsers;

/// <summary>
/// Streaming JSON parser using System.Text.Json for reflection-free parsing.
/// Expects JSON array of objects format.
/// </summary>
public class JsonParser
{
    /// <summary>
    /// Parses a JSON file asynchronously, yielding rows incrementally.
    /// Expects root element to be an array of objects, or navigates to dataRootNode if specified.
    /// </summary>
    public async IAsyncEnumerable<(ImmutableArray<string> ColumnNames, DataRow Row)> ParseAsync(
        string filePath,
        string? dataRootNode = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }
        
        await using var stream = File.OpenRead(filePath);
        
        // Use System.Text.Json streaming API
        using var document = await JsonDocument.ParseAsync(
            stream,
            new JsonDocumentOptions { AllowTrailingCommas = true },
            cancellationToken
        );
        
        // Navigate to data root node if specified
        var dataElement = document.RootElement;
        if (!string.IsNullOrEmpty(dataRootNode))
        {
            dataElement = NavigateToRootNode(document.RootElement, dataRootNode);
        }
        
        // Expect array of objects
        if (dataElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("JSON data root must be an array of objects");
        }
        
        foreach (var element in dataElement.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var (columnNames, cells) = ParseJsonObject(element);
            yield return (columnNames, new DataRow(cells));
        }
    }
    
    /// <summary>
    /// Navigates to a nested element using dot-notation path (e.g., "Details.Data").
    /// </summary>
    private JsonElement NavigateToRootNode(JsonElement root, string path)
    {
        var parts = path.Split('.');
        var current = root;
        
        foreach (var part in parts)
        {
            if (current.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException($"Cannot navigate path '{path}': '{part}' is not an object");
            }
            
            if (!current.TryGetProperty(part, out var next))
            {
                throw new InvalidOperationException($"Data root node path '{path}' not found in JSON");
            }
            
            current = next;
        }
        
        return current;
    }
    
    /// <summary>
    /// Parses a single JSON object into column names and cell values.
    /// </summary>
    private (ImmutableArray<string> ColumnNames, ImmutableArray<CellValue> Cells) ParseJsonObject(JsonElement element)
    {
        var columnNames = ImmutableArray.CreateBuilder<string>();
        var cells = ImmutableArray.CreateBuilder<CellValue>();
        
        foreach (var property in element.EnumerateObject())
        {
            columnNames.Add(property.Name);
            
            var cellValue = property.Value.ValueKind switch
            {
                JsonValueKind.String => new CellValue(property.Value.GetString(), CellType.String),
                JsonValueKind.Number => ParseNumber(property.Value),
                JsonValueKind.True => new CellValue(true, CellType.Boolean),
                JsonValueKind.False => new CellValue(false, CellType.Boolean),
                JsonValueKind.Null => new CellValue(null, CellType.Null),
                _ => new CellValue(property.Value.ToString(), CellType.String)
            };
            
            cells.Add(cellValue);
        }
        
        return (columnNames.ToImmutable(), cells.ToImmutable());
    }
    
    /// <summary>
    /// Parses a JSON number element, inferring whether it's an integer or decimal.
    /// </summary>
    private CellValue ParseNumber(JsonElement element)
    {
        if (element.TryGetInt64(out var longValue))
        {
            return new CellValue(longValue, CellType.Integer);
        }
        
        if (element.TryGetDouble(out var doubleValue))
        {
            return new CellValue(doubleValue, CellType.Decimal);
        }
        
        // Fallback to string representation
        return new CellValue(element.ToString(), CellType.String);
    }
}
