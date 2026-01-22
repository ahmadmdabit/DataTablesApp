using System;
using System.Collections.Immutable;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Implementation of IFilterService for filtering rows by column predicates.
/// </summary>
public class FilterService : IFilterService
{
    /// <summary>
    /// Applies a filter predicate to rows for a specific column.
    /// Returns a new ImmutableArray with only matching rows.
    /// </summary>
    public ImmutableArray<DataRow> ApplyFilter(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        Func<CellValue, bool> predicate
    )
    {
        var builder = ImmutableArray.CreateBuilder<DataRow>();
        
        foreach (var row in rows)
        {
            if (columnIndex >= 0 && columnIndex < row.Cells.Length)
            {
                var cellValue = row.Cells[columnIndex];
                
                if (predicate(cellValue))
                {
                    builder.Add(row);
                }
            }
        }
        
        return builder.ToImmutable();
    }
}
