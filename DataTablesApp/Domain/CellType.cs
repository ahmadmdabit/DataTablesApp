using System;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents the inferred data type of a cell value.
/// </summary>
public enum CellType
{
    String,
    Integer,
    Decimal,
    Boolean,
    DateTime,
    Null
}
