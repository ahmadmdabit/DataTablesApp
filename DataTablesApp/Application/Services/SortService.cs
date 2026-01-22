using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using DataTablesApp.Domain;

namespace DataTablesApp.Application.Services;

/// <summary>
/// Implementation of ISortService for sorting rows by column values.
/// </summary>
public class SortService : ISortService
{
    /// <summary>
    /// Sorts rows by a specific column in the given direction.
    /// Returns a new ImmutableArray with sorted rows.
    /// </summary>
    public ImmutableArray<DataRow> Sort(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        SortDirection direction
    )
    {
        if (columnIndex < 0 || rows.IsEmpty)
        {
            return rows;
        }
        
        var sorted = rows.OrderBy(row =>
        {
            if (columnIndex >= row.Cells.Length)
            {
                return null;
            }
            
            var cellValue = row.Cells[columnIndex].Value;
            return cellValue;
        }, new CellValueComparer());
        
        var result = direction == SortDirection.Descending
            ? sorted.Reverse().ToImmutableArray()
            : sorted.ToImmutableArray();
        
        return result;
    }
    
    /// <summary>
    /// Comparer for cell values that handles different types.
    /// </summary>
    private class CellValueComparer : IComparer<object?>
    {
        public int Compare(object? x, object? y)
        {
            // Handle nulls
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            
            // Try to compare as IComparable
            if (x is IComparable xComparable)
            {
                try
                {
                    return xComparable.CompareTo(y);
                }
                catch
                {
                    // Fall through to string comparison
                }
            }
            
            // Fall back to string comparison
            return string.Compare(x.ToString(), y.ToString(), StringComparison.Ordinal);
        }
    }
}
