using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Service for importing data from files in various formats.
/// </summary>
public interface IDataImportService
{
    /// <summary>
    /// Imports data from a file, returning rows incrementally via IAsyncEnumerable.
    /// Useful for streaming large files without loading entire content into memory.
    /// For JSON files, dataRootNode can specify a nested path (e.g., "Details.Data").
    /// </summary>
    IAsyncEnumerable<DataRow> ImportAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        CancellationToken cancellationToken = default
    );
    
    /// <summary>
    /// Imports data from a file and materializes the complete DataTable.
    /// For JSON files, dataRootNode can specify a nested path (e.g., "Details.Data").
    /// </summary>
    Task<Result<DataTable>> ImportFullAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        CancellationToken cancellationToken = default
    );
}
