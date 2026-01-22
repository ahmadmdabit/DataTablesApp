using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataTablesApp.Application.Services;
using DataTablesApp.Domain;

namespace DataTablesApp.Presentation;

public partial class MainViewModel : ObservableObject
{
    private readonly IDataImportService importService;
    private readonly IDataExportService exportService;
    private readonly IFilterService filterService;
    private readonly ISortService sortService;
    
    [ObservableProperty]
    private DataTable? currentData;
    
    [ObservableProperty]
    private ObservableCollection<DataRowViewModel> displayedRows = new();
    
    [ObservableProperty]
    private ObservableCollection<Dictionary<string, object?>> displayedRowsData = new();
    
    [ObservableProperty]
    private bool isLoading;
    
    [ObservableProperty]
    private string? errorMessage;
    
    [ObservableProperty]
    private string? dataRootNode;
    
    public MainViewModel()
    {
        importService = new DataImportService();
        exportService = new DataExportService();
        filterService = new FilterService();
        sortService = new SortService();
    }
    
    public async Task ImportFileAsync(string filePath)
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var format = DetectFormat(filePath);
            var result = await importService.ImportFullAsync(filePath, format, DataRootNode);
            
            if (result.IsSuccess && result.Value != null)
            {
                CurrentData = result.Value;
                DisplayedRows.Clear();
                DisplayedRowsData.Clear();
                
                foreach (var row in result.Value.Rows)
                {
                    DisplayedRows.Add(new DataRowViewModel(row));
                    
                    // Create dictionary for DataGrid binding
                    var dynamicRow = new Dictionary<string, object?>();
                    for (int i = 0; i < result.Value.Columns.Length; i++)
                    {
                        var columnName = result.Value.Columns[i].Name;
                        var cellValue = i < row.Cells.Length ? row.Cells[i].Value : null;
                        dynamicRow[columnName] = cellValue;
                    }
                    DisplayedRowsData.Add(dynamicRow);
                }
            }
            else if (result.IsFailure)
            {
                ErrorMessage = result.Error;
                throw new InvalidOperationException(result.Error);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    public async Task ExportFileAsync(string filePath)
    {
        if (CurrentData == null) return;
        
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var format = DetectFormat(filePath);
            var builder = System.Collections.Immutable.ImmutableArray.CreateBuilder<DataRow>();
            
            foreach (var vm in DisplayedRows)
            {
                builder.Add(vm.Row);
            }
            
            var exportData = new DataTable(CurrentData.Value.Columns, builder.ToImmutable());
            var result = await exportService.ExportAsync(exportData, filePath, format);
            
            if (result.IsFailure)
            {
                ErrorMessage = result.Error;
                throw new InvalidOperationException(result.Error);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    [RelayCommand]
    private void ApplyFilter(FilterParameters parameters)
    {
        if (CurrentData == null) return;
        
        var filtered = filterService.ApplyFilter(
            CurrentData.Value.Rows,
            parameters.ColumnIndex,
            parameters.Predicate
        );
        
        DisplayedRows.Clear();
        DisplayedRowsData.Clear();
        
        foreach (var row in filtered)
        {
            DisplayedRows.Add(new DataRowViewModel(row));
            
            // Create dictionary for DataGrid binding
            var dynamicRow = new Dictionary<string, object?>();
            for (int i = 0; i < CurrentData.Value.Columns.Length; i++)
            {
                var columnName = CurrentData.Value.Columns[i].Name;
                var cellValue = i < row.Cells.Length ? row.Cells[i].Value : null;
                dynamicRow[columnName] = cellValue;
            }
            DisplayedRowsData.Add(dynamicRow);
        }
    }
    
    [RelayCommand]
    private void ApplySort(SortParameters parameters)
    {
        if (CurrentData == null) return;
        
        var rowsToSort = System.Collections.Immutable.ImmutableArray.CreateBuilder<DataRow>();
        foreach (var vm in DisplayedRows)
        {
            rowsToSort.Add(vm.Row);
        }
        
        var sorted = sortService.Sort(
            rowsToSort.ToImmutable(),
            parameters.ColumnIndex,
            parameters.Direction
        );
        
        DisplayedRows.Clear();
        DisplayedRowsData.Clear();
        
        foreach (var row in sorted)
        {
            DisplayedRows.Add(new DataRowViewModel(row));
            
            // Create dictionary for DataGrid binding
            var dynamicRow = new Dictionary<string, object?>();
            for (int i = 0; i < CurrentData.Value.Columns.Length; i++)
            {
                var columnName = CurrentData.Value.Columns[i].Name;
                var cellValue = i < row.Cells.Length ? row.Cells[i].Value : null;
                dynamicRow[columnName] = cellValue;
            }
            DisplayedRowsData.Add(dynamicRow);
        }
    }
    
    private FileFormat DetectFormat(string filePath)
    {
        var ext = System.IO.Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".csv" => FileFormat.Csv,
            ".json" => FileFormat.Json,
            ".xlsx" => FileFormat.Xlsx,
            ".xml" => FileFormat.Xml,
            ".yaml" or ".yml" => FileFormat.Yaml,
            _ => throw new NotSupportedException($"Format {ext} is not supported")
        };
    }
}

public class DataRowViewModel
{
    public DataRow Row { get; }
    public ObservableCollection<object?> Cells { get; }
    
    public DataRowViewModel(DataRow row)
    {
        Row = row;
        Cells = new ObservableCollection<object?>();
        foreach (var cell in row.Cells)
        {
            Cells.Add(cell.Value);
        }
    }
}

public class FilterParameters
{
    public int ColumnIndex { get; set; }
    public Func<CellValue, bool> Predicate { get; set; }
}

public class SortParameters
{
    public int ColumnIndex { get; set; }
    public SortDirection Direction { get; set; }
}