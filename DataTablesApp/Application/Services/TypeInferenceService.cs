using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Infers column data types by sampling rows.
/// Uses heuristics to detect Integer, Decimal, Boolean, DateTime, and String types.
/// </summary>
public class TypeInferenceService
{
    private const int SampleSize = 100;
    
    /// <summary>
    /// Infers the data type for a column by sampling values.
    /// </summary>
    public CellType InferColumnType(IEnumerable<CellValue> columnSamples)
    {
        var samples = columnSamples.Take(SampleSize).ToList();
        
        if (samples.Count == 0)
        {
            return CellType.String;
        }
        
        // Try most specific types first
        if (samples.All(IsInteger))
        {
            return CellType.Integer;
        }
        
        if (samples.All(IsDecimal))
        {
            return CellType.Decimal;
        }
        
        if (samples.All(IsBoolean))
        {
            return CellType.Boolean;
        }
        
        if (samples.All(IsDateTime))
        {
            return CellType.DateTime;
        }
        
        // Default to string
        return CellType.String;
    }
    
    /// <summary>
    /// Builds column metadata from rows by inferring types.
    /// </summary>
    public ImmutableArray<ColumnMetadata> BuildColumnMetadata(
        ImmutableArray<string> columnNames,
        ImmutableArray<DataRow> rows
    )
    {
        var builder = ImmutableArray.CreateBuilder<ColumnMetadata>();
        
        for (int colIndex = 0; colIndex < columnNames.Length; colIndex++)
        {
            // Sample column values from rows
            var columnSamples = rows
                .Where(r => colIndex < r.Cells.Length)
                .Select(r => r.Cells[colIndex])
                .ToList();
            
            var inferredType = InferColumnType(columnSamples);
            
            builder.Add(new ColumnMetadata(
                columnNames[colIndex],
                colIndex,
                inferredType
            ));
        }
        
        return builder.ToImmutable();
    }
    
    private bool IsInteger(CellValue value)
    {
        if (value.Value is int or long)
        {
            return true;
        }
        
        if (value.Value is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return true;
        }
        
        return false;
    }
    
    private bool IsDecimal(CellValue value)
    {
        if (value.Value is float or double or decimal)
        {
            return true;
        }
        
        if (value.Value is string s && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            return true;
        }
        
        return false;
    }
    
    private bool IsBoolean(CellValue value)
    {
        if (value.Value is bool)
        {
            return true;
        }
        
        if (value.Value is string s && bool.TryParse(s, out _))
        {
            return true;
        }
        
        return false;
    }
    
    private bool IsDateTime(CellValue value)
    {
        if (value.Value is DateTime)
        {
            return true;
        }
        
        if (value.Value is string s && DateTime.TryParse(s, CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
        {
            return true;
        }
        
        return false;
    }
}
