using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;
using DataTablesApp.Infrastructure.Parsers;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Implementation of IDataImportService supporting multiple file formats.
/// </summary>
public class DataImportService : IDataImportService
{
    private readonly TypeInferenceService typeInferenceService;
    
    public DataImportService()
    {
        typeInferenceService = new TypeInferenceService();
    }
    
    /// <summary>
    /// Imports data from a file, returning rows incrementally.
    /// </summary>
    public async IAsyncEnumerable<DataRow> ImportAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        if (format == FileFormat.Json)
        {
            var jsonParser = new JsonParser();
            await foreach (var (_, row) in jsonParser.ParseAsync(filePath, dataRootNode, cancellationToken))
            {
                yield return row;
            }
        }
        else
        {
            var rows = format switch
            {
                FileFormat.Csv => new CsvParser().ParseAsync(filePath, cancellationToken),
                FileFormat.Xlsx => new XlsxParser().ParseAsync(filePath, cancellationToken),
                FileFormat.Xml => new XmlParser().ParseAsync(filePath, cancellationToken),
                FileFormat.Yaml => new YamlParser().ParseAsync(filePath, cancellationToken),
                _ => throw new NotSupportedException($"Format {format} is not yet supported")
            };
            
            await foreach (var row in rows)
            {
                yield return row;
            }
        }
    }
    
    /// <summary>
    /// Imports data from a file and materializes the complete DataTable.
    /// </summary>
    public async Task<Result<DataTable>> ImportFullAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return Result<DataTable>.Failure($"File not found: {filePath}");
            }
            
            var rows = new List<DataRow>();
            var columnNames = ImmutableArray<string>.Empty;
            
            // Handle JSON format specially to extract column names
            if (format == FileFormat.Json)
            {
                var jsonParser = new JsonParser();
                await foreach (var (names, row) in jsonParser.ParseAsync(filePath, dataRootNode, cancellationToken))
                {
                    if (columnNames.IsEmpty)
                    {
                        columnNames = names;
                    }
                    rows.Add(row);
                }
            }
            else
            {
                // Stream rows and collect them for other formats
                await foreach (var row in ImportAsync(filePath, format, dataRootNode, cancellationToken))
                {
                    rows.Add(row);
                }
                
                // Infer column names from first row if not already set
                if (rows.Count > 0 && columnNames.IsEmpty)
                {
                    columnNames = ExtractColumnNames(rows[0]);
                }
            }
            
            if (rows.Count == 0)
            {
                return Result<DataTable>.Failure("File contains no data rows");
            }
            
            // Build column metadata with type inference
            var columns = typeInferenceService.BuildColumnMetadata(
                columnNames,
                rows.ToImmutableArray()
            );
            
            var dataTable = new DataTable(columns, rows.ToImmutableArray());
            return Result<DataTable>.Success(dataTable);
        }
        catch (UnauthorizedAccessException)
        {
            return Result<DataTable>.Failure($"Access denied: {filePath}");
        }
        catch (IOException ex)
        {
            return Result<DataTable>.Failure($"IO error reading file: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            return Result<DataTable>.Failure($"Invalid format: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result<DataTable>.Failure($"Error importing file: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Extracts column names from the first row (used as fallback).
    /// </summary>
    private ImmutableArray<string> ExtractColumnNames(DataRow firstRow)
    {
        var builder = ImmutableArray.CreateBuilder<string>();
        
        for (int i = 0; i < firstRow.Cells.Length; i++)
        {
            builder.Add($"Column{i + 1}");
        }
        
        return builder.ToImmutable();
    }
}
