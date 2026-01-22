using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using DataTablesApp.Domain;

namespace DataTablesApp.Infrastructure.Exporters;

/// <summary>
/// Exports DataTable to YAML format using YamlDotNet.
/// </summary>
public class YamlExporter
{
    private static readonly ISerializer Serializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();
    
    /// <summary>
    /// Exports a DataTable to a YAML file asynchronously.
    /// </summary>
    public async Task ExportAsync(
        DataTable data,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        await Task.Run(() =>
        {
            // Convert DataTable to list of dictionaries
            var rows = new List<Dictionary<string, object?>>();
            
            foreach (var row in data.Rows)
            {
                var rowDict = new Dictionary<string, object?>();
                
                for (int i = 0; i < row.Cells.Length && i < data.Columns.Length; i++)
                {
                    var columnName = data.Columns[i].Name;
                    var cellValue = row.Cells[i].Value;
                    rowDict[columnName] = cellValue;
                }
                
                rows.Add(rowDict);
            }
            
            // Serialize to YAML
            var yaml = Serializer.Serialize(rows);
            
            using var writer = new StreamWriter(filePath);
            writer.Write(yaml);
        }, cancellationToken);
    }
}
