using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;
using DataTablesApp.Infrastructure.Exporters;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Implementation of IDataExportService supporting multiple file formats.
/// </summary>
public class DataExportService : IDataExportService
{
    /// <summary>
    /// Exports a DataTable to a file in the specified format.
    /// </summary>
    public async Task<Result<Unit>> ExportAsync(
        DataTable data,
        string filePath,
        FileFormat format,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var exporter = GetExporter(format);
            await exporter.ExportAsync(data, filePath, cancellationToken);
            return Result<Unit>.Success(new Unit());
        }
        catch (UnauthorizedAccessException)
        {
            return Result<Unit>.Failure($"Access denied: {filePath}");
        }
        catch (IOException ex)
        {
            return Result<Unit>.Failure($"IO error writing file: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result<Unit>.Failure($"Error exporting file: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Gets the appropriate exporter for the file format.
    /// </summary>
    private dynamic GetExporter(FileFormat format)
    {
        return format switch
        {
            FileFormat.Csv => new CsvExporter(),
            FileFormat.Json => new JsonExporter(),
            FileFormat.Xlsx => new XlsxExporter(),
            FileFormat.Xml => new XmlExporter(),
            FileFormat.Yaml => new YamlExporter(),
            _ => throw new NotSupportedException($"Format {format} is not yet supported")
        };
    }
}
