# Design Document: Data Import/Export Viewer

## Overview

This document describes the design for a high-performance WPF data import/export viewer application built on .NET 10. The application uses a layered architecture with immutable domain models, streaming parsers, source-generated serialization, and virtualized UI rendering to achieve minimal resource consumption and responsive performance with large datasets.

The design prioritizes:
- **Zero-allocation patterns**: Span<T>, Memory<T>, ArrayPool, value types
- **Streaming operations**: IAsyncEnumerable<T> for incremental processing
- **Compile-time code generation**: Source generators eliminate runtime reflection
- **Immutability**: Thread-safe data structures prevent race conditions
- **Virtualization**: Render only visible UI elements

## Architecture

### Layered Architecture

The application follows a clean layered architecture:

```
┌─────────────────────────────────────────┐
│      Presentation Layer (WPF)           │
│  - MainWindow, MainViewModel            │
│  - DataGrid with virtualization         │
│  - CommunityToolkit.Mvvm generators     │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│      Application Layer                  │
│  - IDataImportService                   │
│  - IDataExportService                   │
│  - IFilterService                       │
│  - ISortService                         │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│      Infrastructure Layer               │
│  - CsvParser, JsonParser                │
│  - XlsxParser, XmlParser, YamlParser    │
│  - CsvExporter, JsonExporter, etc.      │
└─────────────────────────────────────────┘
                  ↓
┌─────────────────────────────────────────┐
│      Domain Layer                       │
│  - DataTable (record struct)            │
│  - DataRow (record struct)              │
│  - ColumnMetadata (record struct)       │
│  - CellValue (discriminated union)      │
└─────────────────────────────────────────┘
```

### Technology Stack

- **.NET 10**: Latest runtime with performance improvements
- **WPF**: Windows Presentation Foundation for UI
- **CommunityToolkit.Mvvm**: Source generators for MVVM pattern (ObservableProperty, RelayCommand)
- **System.Text.Json**: High-performance JSON with source generators
- **DocumentFormat.OpenXml**: XLSX support with streaming APIs
- **YamlDotNet**: YAML parsing and serialization
- **BenchmarkDotNet**: Performance validation and regression testing

## Components and Interfaces

### Domain Models

All domain models use immutable value types to minimize allocations and ensure thread safety:

```csharp
// Immutable data table structure
public readonly record struct DataTable(
    ImmutableArray<ColumnMetadata> Columns,
    ImmutableArray<DataRow> Rows
);

// Immutable row structure
public readonly record struct DataRow(
    ImmutableArray<CellValue> Cells
);

// Column metadata with inferred type
public readonly record struct ColumnMetadata(
    string Name,
    int Index,
    CellType InferredType
);

// Discriminated union for cell values
public readonly record struct CellValue(
    object? Value,
    CellType Type
);

public enum CellType
{
    String,
    Integer,
    Decimal,
    Boolean,
    DateTime,
    Null
}
```

### Application Services

```csharp
public interface IDataImportService
{
    // Streaming import returns IAsyncEnumerable for incremental processing
    IAsyncEnumerable<DataRow> ImportAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        CancellationToken cancellationToken = default
    );
    
    // Materialize full DataTable after streaming
    Task<Result<DataTable>> ImportFullAsync(
        string filePath,
        FileFormat format,
        string? dataRootNode = null,
        CancellationToken cancellationToken = default
    );
}

public interface IDataExportService
{
    Task ExportAsync(
        DataTable data,
        string filePath,
        FileFormat format,
        CancellationToken cancellationToken = default
    );
}

public interface IFilterService
{
    // Apply filter predicate to rows
    ImmutableArray<DataRow> ApplyFilter(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        Func<CellValue, bool> predicate
    );
}

public interface ISortService
{
    // Sort rows by column
    ImmutableArray<DataRow> Sort(
        ImmutableArray<DataRow> rows,
        int columnIndex,
        SortDirection direction
    );
}

public enum FileFormat
{
    Csv,
    Json,
    Xlsx,
    Xml,
    Yaml
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

### Infrastructure - Parsers

Each parser implements streaming to minimize memory usage:

#### CSV Parser

```csharp
public class CsvParser
{
    private readonly ArrayPool<char> charPool;
    
    public async IAsyncEnumerable<DataRow> ParseAsync(
        string filePath,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        // Use FileStream with async reading
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920, // 80KB buffer
            useAsync: true
        );
        
        using var reader = new StreamReader(stream);
        
        // Rent buffer from pool
        var buffer = charPool.Rent(4096);
        try
        {
            // Parse header line for column names
            var headerLine = await reader.ReadLineAsync(cancellationToken);
            var columns = ParseCsvLine(headerLine.AsSpan(), buffer);
            
            // Stream rows one at a time
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line)) continue;
                
                var cells = ParseCsvLine(line.AsSpan(), buffer);
                yield return new DataRow(cells);
            }
        }
        finally
        {
            charPool.Return(buffer);
        }
    }
    
    // Zero-allocation CSV line parser using Span<char>
    private ImmutableArray<CellValue> ParseCsvLine(
        ReadOnlySpan<char> line,
        Span<char> buffer
    )
    {
        // Parse CSV with proper quote handling
        // Use Span operations to avoid string allocations
        // Return ImmutableArray of CellValue
    }
}
```

#### JSON Parser

```csharp
public class JsonParser
{
    public async IAsyncEnumerable<DataRow> ParseAsync(
        string filePath,
        string? dataRootNode = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        await using var stream = File.OpenRead(filePath);
        
        // Use System.Text.Json streaming API
        using var document = await JsonDocument.ParseAsync(
            stream,
            new JsonDocumentOptions { AllowTrailingCommas = true },
            cancellationToken
        );
        
        // Navigate to data root node if specified
        var dataElement = document.RootElement;
        if (!string.IsNullOrEmpty(dataRootNode))
        {
            dataElement = NavigateToRootNode(document.RootElement, dataRootNode);
        }
        
        // Expect array of objects
        if (dataElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Data root must be an array of objects");
        }
        
        foreach (var element in dataElement.EnumerateArray())
        {
            var cells = ParseJsonObject(element);
            yield return new DataRow(cells);
        }
    }
    
    /// <summary>
    /// Navigates to a nested element using dot-notation path (e.g., "Details.Data").
    /// </summary>
    private JsonElement NavigateToRootNode(JsonElement root, string path)
    {
        var parts = path.Split('.');
        var current = root;
        
        foreach (var part in parts)
        {
            if (current.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException($"Cannot navigate path '{path}': '{part}' is not an object");
            }
            
            if (!current.TryGetProperty(part, out var next))
            {
                throw new InvalidDataException($"Data root node path '{path}' not found in JSON");
            }
            
            current = next;
        }
        
        return current;
    }
    
    private ImmutableArray<CellValue> ParseJsonObject(JsonElement element)
    {
        var builder = ImmutableArray.CreateBuilder<CellValue>();
        
        foreach (var property in element.EnumerateObject())
        {
            var cellValue = property.Value.ValueKind switch
            {
                JsonValueKind.String => new CellValue(property.Value.GetString(), CellType.String),
                JsonValueKind.Number => ParseNumber(property.Value),
                JsonValueKind.True => new CellValue(true, CellType.Boolean),
                JsonValueKind.False => new CellValue(false, CellType.Boolean),
                JsonValueKind.Null => new CellValue(null, CellType.Null),
                _ => new CellValue(property.Value.ToString(), CellType.String)
            };
            
            builder.Add(cellValue);
        }
        
        return builder.ToImmutable();
    }
}
```

#### XLSX Parser

```csharp
public class XlsxParser
{
    public async IAsyncEnumerable<DataRow> ParseAsync(
        string filePath,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        // Use OpenXmlReader for streaming (low memory)
        using var document = SpreadsheetDocument.Open(filePath, false);
        var workbookPart = document.WorkbookPart;
        var worksheetPart = workbookPart.WorksheetParts.First();
        
        using var reader = OpenXmlReader.Create(worksheetPart);
        
        bool isFirstRow = true;
        
        while (reader.Read())
        {
            if (reader.ElementType == typeof(Row))
            {
                var row = (Row)reader.LoadCurrentElement();
                
                if (isFirstRow)
                {
                    // Skip header row or process for column names
                    isFirstRow = false;
                    continue;
                }
                
                var cells = ParseXlsxRow(row, workbookPart);
                yield return new DataRow(cells);
                
                // Allow cancellation between rows
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
    }
    
    private ImmutableArray<CellValue> ParseXlsxRow(
        Row row,
        WorkbookPart workbookPart
    )
    {
        // Parse cells with shared string table lookup
        // Infer types from cell format
    }
}
```

### Infrastructure - Exporters

Exporters mirror parser structure with streaming writes:

```csharp
public class CsvExporter
{
    public async Task ExportAsync(
        DataTable data,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true
        );
        
        await using var writer = new StreamWriter(stream);
        
        // Write header
        var headerLine = string.Join(",", data.Columns.Select(c => EscapeCsv(c.Name)));
        await writer.WriteLineAsync(headerLine.AsMemory(), cancellationToken);
        
        // Write rows
        foreach (var row in data.Rows)
        {
            var values = row.Cells.Select(c => EscapeCsv(c.Value?.ToString() ?? ""));
            var line = string.Join(",", values);
            await writer.WriteLineAsync(line.AsMemory(), cancellationToken);
        }
    }
    
    private string EscapeCsv(string value)
    {
        // Proper CSV escaping with quotes
    }
}
```

### Presentation Layer

```csharp
// MainViewModel using CommunityToolkit.Mvvm source generators
public partial class MainViewModel : ObservableObject
{
    private readonly IDataImportService importService;
    private readonly IDataExportService exportService;
    private readonly IFilterService filterService;
    private readonly ISortService sortService;
    
    [ObservableProperty]
    private DataTable? currentData;
    
    [ObservableProperty]
    private ObservableCollection<DataRowViewModel> displayedRows;
    
    [ObservableProperty]
    private bool isLoading;
    
    [RelayCommand]
    private async Task ImportFileAsync(string filePath)
    {
        IsLoading = true;
        try
        {
            var format = DetectFormat(filePath);
            CurrentData = await importService.ImportFullAsync(filePath, format);
            
            // Marshal to UI thread once
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                DisplayedRows = new ObservableCollection<DataRowViewModel>(
                    CurrentData.Value.Rows.Select(r => new DataRowViewModel(r))
                );
            });
        }
        finally
        {
            IsLoading = false;
        }
    }
    
    [RelayCommand]
    private async Task ExportFileAsync(string filePath)
    {
        if (CurrentData == null) return;
        
        IsLoading = true;
        try
        {
            var format = DetectFormat(filePath);
            
            // Export currently displayed data (with filters/sorting applied)
            var exportData = new DataTable(
                CurrentData.Value.Columns,
                DisplayedRows.Select(vm => vm.Row).ToImmutableArray()
            );
            
            await exportService.ExportAsync(exportData, filePath, format);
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
        
        DisplayedRows = new ObservableCollection<DataRowViewModel>(
            filtered.Select(r => new DataRowViewModel(r))
        );
    }
    
    [RelayCommand]
    private void ApplySort(SortParameters parameters)
    {
        if (CurrentData == null) return;
        
        var sorted = sortService.Sort(
            DisplayedRows.Select(vm => vm.Row).ToImmutableArray(),
            parameters.ColumnIndex,
            parameters.Direction
        );
        
        DisplayedRows = new ObservableCollection<DataRowViewModel>(
            sorted.Select(r => new DataRowViewModel(r))
        );
    }
}

// Lightweight view model wrapper
public class DataRowViewModel
{
    public DataRow Row { get; }
    public ObservableCollection<object?> Cells { get; }
    
    public DataRowViewModel(DataRow row)
    {
        Row = row;
        Cells = new ObservableCollection<object?>(
            row.Cells.Select(c => c.Value)
        );
    }
}
```

### WPF DataGrid Configuration

```xml
<DataGrid
    ItemsSource="{Binding DisplayedRows}"
    AutoGenerateColumns="True"
    IsReadOnly="True"
    EnableRowVirtualization="True"
    EnableColumnVirtualization="True"
    VirtualizingPanel.IsVirtualizing="True"
    VirtualizingPanel.VirtualizationMode="Recycling"
    VirtualizingPanel.CacheLength="20,20"
    VirtualizingPanel.CacheLengthUnit="Item">
    
    <!-- Column header template with sort/filter -->
    <DataGrid.ColumnHeaderStyle>
        <Style TargetType="DataGridColumnHeader">
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="DataGridColumnHeader">
                        <Grid>
                            <TextBlock Text="{Binding Content, RelativeSource={RelativeSource TemplatedParent}}" />
                            <Button Command="{Binding DataContext.ApplySortCommand, RelativeSource={RelativeSource AncestorType=DataGrid}}"
                                    CommandParameter="{Binding Column.DisplayIndex, RelativeSource={RelativeSource TemplatedParent}}" />
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </DataGrid.ColumnHeaderStyle>
</DataGrid>
```

## Data Models

### Type Inference Strategy

Column types are inferred during import by sampling the first N rows:

```csharp
public class TypeInferenceService
{
    private const int SampleSize = 100;
    
    public CellType InferColumnType(IEnumerable<CellValue> columnSamples)
    {
        var samples = columnSamples.Take(SampleSize).ToList();
        
        // Try most specific types first
        if (samples.All(IsInteger)) return CellType.Integer;
        if (samples.All(IsDecimal)) return CellType.Decimal;
        if (samples.All(IsBoolean)) return CellType.Boolean;
        if (samples.All(IsDateTime)) return CellType.DateTime;
        
        // Default to string
        return CellType.String;
    }
    
    private bool IsInteger(CellValue value) =>
        value.Value is int or long or 
        (value.Value is string s && long.TryParse(s, out _));
    
    private bool IsDecimal(CellValue value) =>
        value.Value is float or double or decimal or
        (value.Value is string s && decimal.TryParse(s, out _));
    
    private bool IsBoolean(CellValue value) =>
        value.Value is bool or
        (value.Value is string s && bool.TryParse(s, out _));
    
    private bool IsDateTime(CellValue value) =>
        value.Value is DateTime or
        (value.Value is string s && DateTime.TryParse(s, out _));
}
```


## Correctness Properties

*A property is a characteristic or behavior that should hold true across all valid executions of a system—essentially, a formal statement about what the system should do. Properties serve as the bridge between human-readable specifications and machine-verifiable correctness guarantees.*

### Format Round-Trip Properties

Property 1: CSV Round-Trip Consistency
*For any* valid DataTable, exporting to CSV format and then importing the CSV file should produce an equivalent DataTable with the same column structure and cell values.
**Validates: Requirements 1.1, 5.1**

Property 2: JSON Round-Trip Consistency
*For any* valid DataTable, exporting to JSON format and then importing the JSON file should produce an equivalent DataTable with the same column structure and cell values.
**Validates: Requirements 1.2, 5.2**

Property 3: XLSX Round-Trip Consistency
*For any* valid DataTable, exporting to XLSX format and then importing the XLSX file should produce an equivalent DataTable with the same column structure and cell values.
**Validates: Requirements 1.3, 5.3**

Property 4: XML Round-Trip Consistency
*For any* valid DataTable, exporting to XML format and then importing the XML file should produce an equivalent DataTable with the same column structure and cell values.
**Validates: Requirements 1.4, 5.4**

Property 5: YAML Round-Trip Consistency
*For any* valid DataTable, exporting to YAML format and then importing the YAML file should produce an equivalent DataTable with the same column structure and cell values.
**Validates: Requirements 1.5, 5.5**

### Type Inference Properties

Property 6: Type Inference Correctness
*For any* column containing homogeneous data of a specific type (all integers, all decimals, all booleans, or all dates), the type inference service should correctly identify that type rather than defaulting to string.
**Validates: Requirements 1.6**

### Error Handling Properties

Property 7: Malformed Data Error Reporting
*For any* file containing invalid format data, the import service should return an error result (not throw unhandled exceptions) with a descriptive message indicating the nature of the parsing issue.
**Validates: Requirements 1.7**

Property 8: File Access Error Reporting
*For any* file path that cannot be opened (non-existent, access denied, locked), the import service should return an error result with a message indicating the file path and access issue.
**Validates: Requirements 12.1**

Property 9: Export Error Reporting
*For any* export operation that fails (disk full, access denied, invalid path), the export service should return an error result with a message indicating the reason for failure.
**Validates: Requirements 12.3**

Property 10: Error Logging
*For any* error that occurs during import, export, or data operations, the system should log the error details to the configured logging system.
**Validates: Requirements 12.4**

### Display Properties

Property 11: Complete Data Display
*For any* DataTable loaded into the DataGrid, all rows from the DataTable should be present in the DataGrid's ItemsSource collection.
**Validates: Requirements 2.1**

Property 12: Virtualization Behavior
*For any* DataTable with more rows than fit in the viewport, the DataGrid's visual tree should contain only the rendered visible rows plus a small buffer, not all rows.
**Validates: Requirements 2.2**

### Filter Properties

Property 13: Single Filter Correctness
*For any* DataTable and any filter predicate applied to a column, all rows displayed in the DataGrid should satisfy the filter predicate.
**Validates: Requirements 3.1**

Property 14: Multiple Filter Composition
*For any* DataTable and any set of filter predicates applied to different columns, all rows displayed in the DataGrid should satisfy all filter predicates simultaneously (AND logic).
**Validates: Requirements 3.2**

Property 15: Filter Removal Inverse
*For any* DataTable with an applied filter, removing the filter should restore the displayed rows to match the original unfiltered DataTable.
**Validates: Requirements 3.3**

### Sort Properties

Property 16: Ascending Sort Correctness
*For any* DataTable and any column, sorting by that column in ascending order should result in displayed rows where each row's value in that column is less than or equal to the next row's value.
**Validates: Requirements 4.1**

Property 17: Descending Sort Correctness
*For any* DataTable and any column, sorting by that column in descending order should result in displayed rows where each row's value in that column is greater than or equal to the next row's value.
**Validates: Requirements 4.2**

Property 18: Sort Preserves Filter
*For any* DataTable with active filters, applying a sort operation should not change which rows are visible, only their display order.
**Validates: Requirements 4.3**

### Export Properties

Property 19: Export Respects Active Filters
*For any* DataTable with active filters, exporting the data should write only the currently visible (filtered) rows to the output file, not all rows from the original DataTable.
**Validates: Requirements 5.6**

Property 20: Export Respects Sort Order
*For any* DataTable with active sorting, exporting the data should write rows in the currently displayed sort order, not the original import order.
**Validates: Requirements 5.7**

### Async Execution Properties

Property 21: Import Operations Are Non-Blocking
*For any* file import operation, the import method should return a Task and complete asynchronously without blocking the calling thread.
**Validates: Requirements 9.1**

Property 22: Export Operations Are Non-Blocking
*For any* file export operation, the export method should return a Task and complete asynchronously without blocking the calling thread.
**Validates: Requirements 9.2**

## Error Handling

### Error Categories

1. **File Access Errors**
   - File not found
   - Access denied
   - File locked by another process
   - Invalid file path

2. **Parsing Errors**
   - Malformed CSV (unclosed quotes, inconsistent column counts)
   - Invalid JSON syntax
   - Corrupted XLSX file
   - Invalid XML structure
   - Invalid YAML syntax

3. **Export Errors**
   - Disk full
   - Write access denied
   - Invalid output path

4. **Data Validation Errors**
   - Empty file
   - No columns detected
   - Inconsistent row lengths

### Error Handling Strategy

All errors are handled through a Result<T> pattern to avoid exceptions in the hot path:

```csharp
public readonly record struct Result<T>
{
    public T? Value { get; init; }
    public string? Error { get; init; }
    public bool IsSuccess => Error == null;
    public bool IsFailure => Error != null;
    
    public static Result<T> Success(T value) => new() { Value = value };
    public static Result<T> Failure(string error) => new() { Error = error };
}

// Usage in services
public async Task<Result<DataTable>> ImportFullAsync(
    string filePath,
    FileFormat format,
    CancellationToken cancellationToken = default
)
{
    try
    {
        if (!File.Exists(filePath))
        {
            return Result<DataTable>.Failure($"File not found: {filePath}");
        }
        
        var parser = GetParser(format);
        var rows = new List<DataRow>();
        
        await foreach (var row in parser.ParseAsync(filePath, cancellationToken))
        {
            rows.Add(row);
        }
        
        var columns = InferColumns(rows);
        var dataTable = new DataTable(columns, rows.ToImmutableArray());
        
        return Result<DataTable>.Success(dataTable);
    }
    catch (UnauthorizedAccessException ex)
    {
        logger.LogError(ex, "Access denied: {FilePath}", filePath);
        return Result<DataTable>.Failure($"Access denied: {filePath}");
    }
    catch (IOException ex)
    {
        logger.LogError(ex, "IO error reading file: {FilePath}", filePath);
        return Result<DataTable>.Failure($"Cannot read file: {ex.Message}");
    }
    catch (FormatException ex)
    {
        logger.LogError(ex, "Invalid format in file: {FilePath}", filePath);
        return Result<DataTable>.Failure($"Invalid format: {ex.Message}");
    }
}
```

### Error Display

Errors are displayed to users through:
1. **Status bar messages** for transient errors
2. **Modal dialogs** for critical errors requiring acknowledgment
3. **Inline validation** for user input errors

## Testing Strategy

### Dual Testing Approach

The application uses both unit tests and property-based tests for comprehensive coverage:

**Unit Tests** focus on:
- Specific examples demonstrating correct behavior
- Edge cases (empty files, single row, single column)
- Error conditions (malformed data, missing files)
- Integration points between components

**Property-Based Tests** focus on:
- Universal properties that hold for all inputs
- Round-trip consistency across formats
- Filter and sort correctness across random data
- Type inference across various data patterns

### Property-Based Testing Configuration

**Framework**: Use FsCheck or CsCheck for .NET property-based testing

**Configuration**:
- Minimum 100 iterations per property test
- Custom generators for DataTable, DataRow, and CellValue
- Shrinking enabled to find minimal failing cases

**Test Tagging**:
Each property test must include a comment referencing the design property:

```csharp
[Property]
public Property CsvRoundTripConsistency()
{
    // Feature: data-import-export-viewer, Property 1: CSV Round-Trip Consistency
    return Prop.ForAll(
        DataTableGenerator.Arbitrary(),
        async dataTable =>
        {
            var tempFile = Path.GetTempFileName() + ".csv";
            try
            {
                await exporter.ExportAsync(dataTable, tempFile, FileFormat.Csv);
                var result = await importer.ImportFullAsync(tempFile, FileFormat.Csv);
                
                return result.IsSuccess && 
                       DataTableEquals(dataTable, result.Value);
            }
            finally
            {
                File.Delete(tempFile);
            }
        }
    );
}
```

### Performance Testing

**Framework**: BenchmarkDotNet for performance validation

**Benchmarks**:
1. Import 10,000 rows (target: <100ms, <10MB allocation)
2. Import 1,000 rows (target: <1KB allocation during import)
3. DataGrid initial render (target: <50ms)
4. Filter operation on 10,000 rows (target: <50ms)
5. Sort operation on 10,000 rows (target: <50ms)

**Example Benchmark**:

```csharp
[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net80)]
public class ImportBenchmarks
{
    private string testFile;
    private IDataImportService importService;
    
    [GlobalSetup]
    public void Setup()
    {
        // Generate test CSV with 10,000 rows
        testFile = GenerateTestCsv(10_000);
        importService = new DataImportService();
    }
    
    [Benchmark]
    [Arguments(10_000)]
    public async Task<DataTable> ImportCsv10000Rows(int rowCount)
    {
        var result = await importService.ImportFullAsync(testFile, FileFormat.Csv);
        return result.Value;
    }
    
    [GlobalCleanup]
    public void Cleanup()
    {
        File.Delete(testFile);
    }
}
```

### Test Organization

```
tests/
├── DataImportExportViewer.UnitTests/
│   ├── Domain/
│   │   ├── DataTableTests.cs
│   │   └── TypeInferenceTests.cs
│   ├── Infrastructure/
│   │   ├── CsvParserTests.cs
│   │   ├── JsonParserTests.cs
│   │   └── XlsxParserTests.cs
│   └── Application/
│       ├── FilterServiceTests.cs
│       └── SortServiceTests.cs
├── DataImportExportViewer.PropertyTests/
│   ├── RoundTripProperties.cs
│   ├── FilterProperties.cs
│   ├── SortProperties.cs
│   └── Generators/
│       ├── DataTableGenerator.cs
│       └── CellValueGenerator.cs
└── DataImportExportViewer.Benchmarks/
    ├── ImportBenchmarks.cs
    ├── ExportBenchmarks.cs
    └── UiBenchmarks.cs
```

### Continuous Integration

All tests run on every commit:
1. Unit tests (fast feedback)
2. Property tests (comprehensive validation)
3. Benchmarks (performance regression detection)

Performance budgets are enforced:
- Import 10,000 rows: <100ms, <10MB
- Import 1,000 rows: <1KB allocation
- Any regression >5% fails the build
