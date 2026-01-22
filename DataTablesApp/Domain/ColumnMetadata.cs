using System;

namespace DataTablesApp.Domain;

/// <summary>
/// Represents immutable metadata for a column including name, index, and inferred type.
/// Uses record struct for zero-allocation semantics.
/// </summary>
public readonly record struct ColumnMetadata(
    string Name,
    int Index,
    CellType InferredType
);
