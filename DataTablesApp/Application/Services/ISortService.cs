using System;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Service for sorting rows by column values.
/// </summary>
public interface ISortService
{
    /// <summary>
    /// Sorts rows by a specific column in the given direction.
    /// </summary>
    ImmutableArray<DataRow> Sort(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        SortDirection direction
    );
}
