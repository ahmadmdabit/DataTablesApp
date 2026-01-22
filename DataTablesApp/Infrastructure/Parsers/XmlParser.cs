using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Parsers;

/// <summary>
/// Streaming XML parser using XmlReader for memory-efficient parsing.
/// Expects XML structure with root element containing row elements.
/// </summary>
public class XmlParser
{
    private const string DefaultRowElement = "row";
    private const string DefaultCellElement = "cell";
    
    /// <summary>
    /// Parses an XML file asynchronously, yielding rows incrementally.
    /// Uses streaming mode to minimize memory allocation.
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
        
        var settings = new XmlReaderSettings
        {
            Async = true,
            ConformanceLevel = ConformanceLevel.Document,
            IgnoreWhitespace = true,
            IgnoreComments = true
        };
        
        await using var stream = File.OpenRead(filePath);
        using var reader = XmlReader.Create(stream, settings);
        
        bool isFirstRow = true;
        
        while (await reader.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            if (reader.NodeType == XmlNodeType.Element && reader.Name == DefaultRowElement)
            {
                if (isFirstRow)
                {
                    // Skip header row
                    isFirstRow = false;
                    continue;
                }
                
                var cells = await ParseXmlRow(reader);
                yield return new DataRow(cells);
            }
        }
    }
    
    /// <summary>
    /// Parses a single XML row element into a DataRow.
    /// </summary>
    private async Task<ImmutableArray<CellValue>> ParseXmlRow(XmlReader reader)
    {
        var builder = ImmutableArray.CreateBuilder<CellValue>();
        
        if (reader.IsEmptyElement)
        {
            return builder.ToImmutable();
        }
        
        int depth = reader.Depth;
        
        while (await reader.ReadAsync())
        {
            if (reader.Depth <= depth)
            {
                break;
            }
            
            if (reader.NodeType == XmlNodeType.Element && reader.Name == DefaultCellElement)
            {
                var cellValue = await ParseXmlCell(reader);
                builder.Add(cellValue);
            }
        }
        
        return builder.ToImmutable();
    }
    
    /// <summary>
    /// Parses a single XML cell element.
    /// </summary>
    private async Task<CellValue> ParseXmlCell(XmlReader reader)
    {
        var typeAttr = reader.GetAttribute("type");
        
        if (reader.IsEmptyElement)
        {
            return new CellValue(null, CellType.Null);
        }
        
        string? cellText = null;
        
        while (await reader.ReadAsync())
        {
            if (reader.NodeType == XmlNodeType.Text)
            {
                cellText = reader.Value;
            }
            else if (reader.NodeType == XmlNodeType.EndElement && reader.Name == DefaultCellElement)
            {
                break;
            }
        }
        
        if (string.IsNullOrEmpty(cellText))
        {
            return new CellValue(null, CellType.Null);
        }
        
        return typeAttr switch
        {
            "integer" => ParseInteger(cellText),
            "decimal" => ParseDecimal(cellText),
            "boolean" => ParseBoolean(cellText),
            "datetime" => ParseDateTime(cellText),
            _ => new CellValue(cellText, CellType.String)
        };
    }
    
    private CellValue ParseInteger(string value)
    {
        if (long.TryParse(value, out var result))
        {
            return new CellValue(result, CellType.Integer);
        }
        return new CellValue(value, CellType.String);
    }
    
    private CellValue ParseDecimal(string value)
    {
        if (double.TryParse(value, out var result))
        {
            return new CellValue(result, CellType.Decimal);
        }
        return new CellValue(value, CellType.String);
    }
    
    private CellValue ParseBoolean(string value)
    {
        if (bool.TryParse(value, out var result))
        {
            return new CellValue(result, CellType.Boolean);
        }
        return new CellValue(value, CellType.String);
    }
    
    private CellValue ParseDateTime(string value)
    {
        if (DateTime.TryParse(value, out var result))
        {
            return new CellValue(result, CellType.DateTime);
        }
        return new CellValue(value, CellType.String);
    }
}
