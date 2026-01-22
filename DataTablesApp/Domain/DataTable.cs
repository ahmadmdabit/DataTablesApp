using System;
using System.Collections.Immutable;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents an immutable collection of rows and column metadata.
/// Uses ImmutableArray for thread-safe, zero-allocation semantics.
/// </summary>
public readonly record struct DataTable(
    ImmutableArray<ColumnMetadata> Columns,
    ImmutableArray<DataRow> Rows
);
