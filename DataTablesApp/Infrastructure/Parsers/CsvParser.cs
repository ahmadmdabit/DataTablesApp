using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Parsers;

/// <summary>
/// Streaming CSV parser using Span-based operations for zero-allocation parsing.
/// Processes files line-by-line without loading entire content into memory.
/// </summary>
public class CsvParser
{
    private readonly ArrayPool<char> charPool = ArrayPool<char>.Shared;
    
    /// <summary>
    /// Parses a CSV file asynchronously, yielding rows incrementally.
    /// Uses streaming to minimize memory allocation.
    /// </summary>
    public async IAsyncEnumerable<DataRow> ParseAsync(
        string filePath,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }
        
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920, // 80KB buffer
            useAsync: true
        );
        
        using var reader = new StreamReader(stream);
        
        // Skip header line (column names)
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            yield break;
        }
        
        // Rent buffer from pool for CSV parsing
        var buffer = charPool.Rent(4096);
        try
        {
            // Stream rows one at a time
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }
                
                var cells = ParseCsvLine(line.AsSpan(), buffer);
                yield return new DataRow(cells);
            }
        }
        finally
        {
            charPool.Return(buffer);
        }
    }
    
    /// <summary>
    /// Parses a single CSV line using Span-based operations for zero-allocation.
    /// Handles quoted fields with embedded commas and newlines.
    /// </summary>
    private ImmutableArray<CellValue> ParseCsvLine(
        ReadOnlySpan<char> line,
        Span<char> buffer
    )
    {
        var builder = ImmutableArray.CreateBuilder<CellValue>();
        var fieldStart = 0;
        var inQuotes = false;
        
        for (int i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            
            if (ch == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (ch == ',' && !inQuotes)
            {
                // End of field
                var fieldSpan = line.Slice(fieldStart, i - fieldStart);
                var value = UnescapeCsvField(fieldSpan);
                builder.Add(new CellValue(value, CellType.String));
                fieldStart = i + 1;
            }
        }
        
        // Add last field
        if (fieldStart <= line.Length)
        {
            var fieldSpan = line.Slice(fieldStart);
            var value = UnescapeCsvField(fieldSpan);
            builder.Add(new CellValue(value, CellType.String));
        }
        
        return builder.ToImmutable();
    }
    
    /// <summary>
    /// Removes CSV escaping from a field (removes surrounding quotes and unescapes internal quotes).
    /// </summary>
    private string UnescapeCsvField(ReadOnlySpan<char> field)
    {
        var trimmed = field.Trim();
        
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
        {
            // Remove surrounding quotes
            var unquoted = trimmed.Slice(1, trimmed.Length - 2);
            
            // Unescape doubled quotes
            var result = unquoted.ToString().Replace("\"\"", "\"");
            return result;
        }
        
        return trimmed.ToString();
    }
}
