using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DataTablesApp.Domain;
using DomainCellType = DataTablesApp.Domain.CellType;

namespace DataTablesApp.Infrastructure.Parsers;

/// <summary>
/// Streaming XLSX parser using OpenXmlReader for memory-efficient parsing.
/// Processes rows incrementally without loading entire workbook into memory.
/// </summary>
public class XlsxParser
{
    /// <summary>
    /// Parses an XLSX file asynchronously, yielding rows incrementally.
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
        
        using var document = SpreadsheetDocument.Open(filePath, false);
        var workbookPart = document.WorkbookPart;
        
        if (workbookPart == null)
        {
            throw new InvalidOperationException("Invalid XLSX file: no workbook part found");
        }
        
        var worksheetPart = workbookPart.WorksheetParts.FirstOrDefault();
        if (worksheetPart == null)
        {
            throw new InvalidOperationException("Invalid XLSX file: no worksheet found");
        }
        
        using var reader = OpenXmlReader.Create(worksheetPart);
        
        bool isFirstRow = true;
        
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            if (reader.ElementType == typeof(Row))
            {
                var row = (Row)reader.LoadCurrentElement();
                
                if (isFirstRow)
                {
                    // Skip header row
                    isFirstRow = false;
                    continue;
                }
                
                var cells = ParseXlsxRow(row, workbookPart);
                yield return new DataRow(cells);
            }
        }
    }
    
    /// <summary>
    /// Parses a single XLSX row into a DataRow.
    /// </summary>
    private ImmutableArray<Domain.CellValue> ParseXlsxRow(Row row, WorkbookPart workbookPart)
    {
        var builder = ImmutableArray.CreateBuilder<Domain.CellValue>();
        var sharedStringTable = workbookPart.SharedStringTablePart?.SharedStringTable;
        
        foreach (var cell in row.Elements<Cell>())
        {
            var cellValue = ParseXlsxCell(cell, sharedStringTable);
            builder.Add(cellValue);
        }
        
        return builder.ToImmutable();
    }
    
    /// <summary>
    /// Parses a single XLSX cell value.
    /// </summary>
    private Domain.CellValue ParseXlsxCell(Cell cell, SharedStringTable? sharedStringTable)
    {
        if (cell.CellValue == null)
        {
            return new Domain.CellValue(null, DomainCellType.Null);
        }
        
        var cellType = cell.DataType;
        var cellValue = cell.CellValue.Text;
        
        if (cellType == null)
        {
            return ParseNumber(cellValue);
        }
        
        if (cellType.Value == CellValues.SharedString)
        {
            return ParseSharedString(int.Parse(cellValue), sharedStringTable);
        }
        else if (cellType.Value == CellValues.Boolean)
        {
            return new Domain.CellValue(cellValue == "1", DomainCellType.Boolean);
        }
        else if (cellType.Value == CellValues.Number)
        {
            return ParseNumber(cellValue);
        }
        else if (cellType.Value == CellValues.Date)
        {
            return ParseDate(cellValue);
        }
        
        return new Domain.CellValue(cellValue, DomainCellType.String);
    }
    
    /// <summary>
    /// Parses a shared string reference.
    /// </summary>
    private Domain.CellValue ParseSharedString(int index, SharedStringTable? sharedStringTable)
    {
        if (sharedStringTable == null || index < 0 || index >= sharedStringTable.Count)
        {
            return new Domain.CellValue(null, DomainCellType.Null);
        }
        
        var sharedStringItem = sharedStringTable.ElementAt(index);
        var text = sharedStringItem.InnerText;
        
        return new Domain.CellValue(text, DomainCellType.String);
    }
    
    /// <summary>
    /// Parses a numeric cell value.
    /// </summary>
    private Domain.CellValue ParseNumber(string value)
    {
        if (long.TryParse(value, out var longValue))
        {
            return new Domain.CellValue(longValue, DomainCellType.Integer);
        }
        
        if (double.TryParse(value, out var doubleValue))
        {
            return new Domain.CellValue(doubleValue, DomainCellType.Decimal);
        }
        
        return new Domain.CellValue(value, DomainCellType.String);
    }
    
    /// <summary>
    /// Parses a date cell value.
    /// </summary>
    private Domain.CellValue ParseDate(string value)
    {
        if (double.TryParse(value, out var dateSerial))
        {
            try
            {
                // Excel date serial number (days since 1900-01-01)
                var date = new DateTime(1900, 1, 1).AddDays(dateSerial - 2);
                return new Domain.CellValue(date, DomainCellType.DateTime);
            }
            catch
            {
                return new Domain.CellValue(value, DomainCellType.String);
            }
        }
        
        return new Domain.CellValue(value, DomainCellType.String);
    }
}
