using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using YamlDotNet.RepresentationModel;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Parsers;

/// <summary>
/// YAML parser using YamlDotNet for parsing YAML documents.
/// Expects YAML array of objects format.
/// </summary>
public class YamlParser
{
    /// <summary>
    /// Parses a YAML file asynchronously, yielding rows incrementally.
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
        
        using var reader = new StreamReader(filePath);
        var yaml = new YamlStream();
        
        await Task.Run(() => yaml.Load(reader), cancellationToken);
        
        if (yaml.Documents.Count == 0)
        {
            yield break;
        }
        
        var rootNode = yaml.Documents[0].RootNode;
        
        if (rootNode is not YamlSequenceNode sequenceNode)
        {
            throw new InvalidOperationException("YAML root must be a sequence (array) of objects");
        }
        
        bool isFirstRow = true;
        
        foreach (var node in sequenceNode.Children)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            if (isFirstRow)
            {
                // Skip header row
                isFirstRow = false;
                continue;
            }
            
            if (node is YamlMappingNode mappingNode)
            {
                var cells = ParseYamlMapping(mappingNode);
                yield return new DataRow(cells);
            }
        }
    }
    
    /// <summary>
    /// Parses a YAML mapping (object) into a DataRow.
    /// </summary>
    private ImmutableArray<CellValue> ParseYamlMapping(YamlMappingNode mapping)
    {
        var builder = ImmutableArray.CreateBuilder<CellValue>();
        
        foreach (var pair in mapping.Children)
        {
            var cellValue = ParseYamlNode(pair.Value);
            builder.Add(cellValue);
        }
        
        return builder.ToImmutable();
    }
    
    /// <summary>
    /// Parses a YAML node into a CellValue.
    /// </summary>
    private CellValue ParseYamlNode(YamlNode node)
    {
        return node switch
        {
            YamlScalarNode scalarNode => ParseYamlScalar(scalarNode),
            YamlSequenceNode => new CellValue(node.ToString(), CellType.String),
            YamlMappingNode => new CellValue(node.ToString(), CellType.String),
            _ => new CellValue(null, CellType.Null)
        };
    }
    
    /// <summary>
    /// Parses a YAML scalar value with type inference.
    /// </summary>
    private CellValue ParseYamlScalar(YamlScalarNode scalar)
    {
        var value = scalar.Value;
        
        if (string.IsNullOrEmpty(value) || value == "null")
        {
            return new CellValue(null, CellType.Null);
        }
        
        // Try to infer type
        if (bool.TryParse(value, out var boolValue))
        {
            return new CellValue(boolValue, CellType.Boolean);
        }
        
        if (long.TryParse(value, out var longValue))
        {
            return new CellValue(longValue, CellType.Integer);
        }
        
        if (double.TryParse(value, out var doubleValue))
        {
            return new CellValue(doubleValue, CellType.Decimal);
        }
        
        if (DateTime.TryParse(value, out var dateValue))
        {
            return new CellValue(dateValue, CellType.DateTime);
        }
        
        return new CellValue(value, CellType.String);
    }
}
