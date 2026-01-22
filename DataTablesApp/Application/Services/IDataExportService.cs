using System;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Service for exporting DataTable to files in various formats.
/// </summary>
public interface IDataExportService
{
    /// <summary>
    /// Exports a DataTable to a file in the specified format.
    /// </summary>
    Task<Result<Unit>> ExportAsync(
        DataTable data,
        string filePath,
        FileFormat format,
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// Represents a unit type (void equivalent for Result pattern).
/// </summary>
public readonly record struct Unit;
