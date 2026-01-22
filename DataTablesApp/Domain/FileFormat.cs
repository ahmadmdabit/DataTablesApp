using System;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents supported file formats for import and export.
/// </summary>
public enum FileFormat
{
    Csv,
    Json,
    Xlsx,
    Xml,
    Yaml
}
