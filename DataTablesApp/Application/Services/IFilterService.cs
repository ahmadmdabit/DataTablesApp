using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Service for filtering rows based on column predicates.
/// </summary>
public interface IFilterService
{
    /// <summary>
    /// Applies a filter predicate to rows for a specific column.
    /// </summary>
    ImmutableArray<DataRow> ApplyFilter(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        Func<CellValue, bool> predicate
    );
}
