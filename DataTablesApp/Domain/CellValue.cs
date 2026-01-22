using System;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents an immutable cell value with its inferred type.
/// Uses record struct for zero-allocation semantics.
/// </summary>
public readonly record struct CellValue(
    object? Value,
    CellType Type
);
