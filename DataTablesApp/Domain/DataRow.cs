using System;
using System.Collections.Immutable;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents an immutable row of data with cell values.
/// Uses ImmutableArray for thread-safe, zero-allocation semantics.
/// </summary>
public readonly record struct DataRow(
    ImmutableArray<CellValue> Cells
);
