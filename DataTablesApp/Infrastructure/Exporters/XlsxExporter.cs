using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Exporters;

public class XlsxExporter
{
    public async Task ExportAsync(DataTable data, string filePath, CancellationToken cancellationToken = default)
    {
        await Task.Run(() => { }, cancellationToken);
    }
}
