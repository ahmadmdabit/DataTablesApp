<p align="center">
  <a href="#" target="_blank">
    <img src="DataTablesApp/Presentation/Resources/Images/datatables-app.png" width="96" alt="Project Logo">
  </a>
</p>

# Data Import/Export Viewer

A high-performance WPF desktop application for importing, viewing, filtering, sorting, and exporting tabular data across multiple file formats.

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-MIT-black.svg)](LICENSE.txt)
[![Platform](https://img.shields.io/badge/platform-Windows-green)](https://www.microsoft.com/windows)

## Features

### Supported File Formats
- **CSV** - Comma-separated values
- **JSON** - JavaScript Object Notation with nested data support
- **XLSX** - Microsoft Excel spreadsheets
- **XML** - Extensible Markup Language
- **YAML** - YAML Ain't Markup Language

### Data Operations
- **Sort** - Ascending/descending sort by column via column header buttons
- **Filter** - Text-based filtering via column header textboxes
- **Export** - Save filtered/sorted data to any supported format
- **Type Inference** - Automatic detection of Integer, Decimal, Boolean, DateTime, and String types

### Implementation Details
- **Streaming parsers** - Uses `IAsyncEnumerable<T>` for row-by-row processing
- **Virtualized DataGrid** - WPF virtualization enabled for large datasets
- **Async operations** - Non-blocking UI with async/await pattern
- **Immutable data structures** - Uses `ImmutableArray<T>` for thread safety
- **Result pattern** - Functional error handling with `Result<T>` type

### JSON-Specific Features
- **Root node navigation** - Import nested JSON using dot-notation paths (e.g., `data` or `response.items`)
- **Column name extraction** - Displays actual JSON property names as column headers

## Prerequisites

- Windows 10/11
- .NET 10.0 SDK
- Visual Studio 2022 or Visual Studio Code (optional)

## Building

```bash
# Clone repository
git clone <repository-url>
cd DataTablesApp

# Restore dependencies
dotnet restore

# Build
dotnet build

# Run
dotnet run --project DataTablesApp
```

## Usage

### Import File
1. Click "Import File" button
2. Select a file (CSV, JSON, XLSX, XML, or YAML)
3. For nested JSON, enter the data root node path in the "Data Root Node" textbox (e.g., `data`)
4. Data displays in the DataGrid

### Sort Data
- Click ▲ (ascending) or ▼ (descending) button in column header

### Filter Data
- Type text in the filter textbox below column name
- Click 🔍 button or press Enter
- Filter performs case-insensitive substring matching

### Export Data
1. Click "Export File" button
2. Choose format and destination
3. Exported file contains currently displayed data (respects active filters and sort)

## Architecture

### Project Structure

```
DataTablesApp/
├── Domain/                    # Immutable domain models
│   ├── DataTable.cs          # Record struct with Columns and Rows
│   ├── DataRow.cs            # Record struct with Cells array
│   ├── ColumnMetadata.cs     # Record struct with Name and InferredType
│   ├── CellValue.cs          # Record struct with Value and Type
│   └── Result.cs             # Result<T> for error handling
├── Infrastructure/
│   ├── Parsers/              # File format parsers
│   │   ├── CsvParser.cs     # Span<char> and ArrayPool for zero-allocation
│   │   ├── JsonParser.cs    # System.Text.Json streaming API
│   │   ├── XlsxParser.cs    # OpenXmlReader streaming mode
│   │   ├── XmlParser.cs     # XmlReader async streaming
│   │   └── YamlParser.cs    # YamlDotNet
│   └── Exporters/            # File format exporters
│       ├── CsvExporter.cs
│       ├── JsonExporter.cs
│       ├── XlsxExporter.cs
│       ├── XmlExporter.cs
│       └── YamlExporter.cs
├── Application/Services/      # Business logic
│   ├── DataImportService.cs  # Coordinates parsing and type inference
│   ├── DataExportService.cs  # Coordinates export operations
│   ├── FilterService.cs      # Applies filter predicates to rows
│   ├── SortService.cs        # Sorts rows by column index
│   └── TypeInferenceService.cs # Infers column types from data
└── Presentation/              # WPF UI
    ├── MainViewModel.cs      # MVVM ViewModel with CommunityToolkit.Mvvm
    ├── MainWindow.xaml       # DataGrid with custom column headers
    └── MainWindow.xaml.cs    # Code-behind with event wiring
```

### Design Patterns

- **Clean Architecture** - Separation of Domain, Infrastructure, Application, and Presentation layers
- **MVVM** - Model-View-ViewModel pattern with `CommunityToolkit.Mvvm` source generators
- **Result Pattern** - `Result<T>` type for error handling without exceptions
- **Streaming** - `IAsyncEnumerable<T>` for memory-efficient file processing
- **Immutability** - Record structs and `ImmutableArray<T>` throughout domain layer

## Dependencies

| Package | Purpose |
|---------|---------|
| CommunityToolkit.Mvvm | MVVM source generators (`ObservableProperty`, `RelayCommand`) |
| DocumentFormat.OpenXml | XLSX file parsing and export |
| YamlDotNet | YAML file parsing and export |

## Known Limitations

- **No unit tests** - Test coverage is currently 0%
- **No benchmarks** - Performance characteristics are not measured
- **No multi-column sort** - Only single-column sort is supported
- **No complex filters** - Only simple substring matching, no AND/OR logic
- **No column reordering** - Column order is fixed from source data
- **No data validation** - Invalid data may cause runtime errors
- **Windows only** - WPF is Windows-specific

## Implementation Notes

### CSV Parser
- Uses `Span<char>` for zero-allocation line parsing
- Uses `ArrayPool<char>` for buffer management
- Handles quoted fields with embedded commas and newlines

### JSON Parser
- Uses `System.Text.Json` with `JsonDocument.ParseAsync`
- Returns tuple of `(ImmutableArray<string> ColumnNames, DataRow Row)` to extract property names
- Supports dot-notation navigation for nested objects (e.g., `Details.Data`)

### XLSX Parser
- Uses `OpenXmlReader` in streaming mode
- Resolves shared string table references
- Infers types from cell formats

### DataGrid Binding
- Uses `Dictionary<string, object?>` for dynamic column binding
- Manually generates `DataGridTextColumn` instances with indexer binding syntax `[columnName]`
- Column header events wired via `Dispatcher.BeginInvoke(DispatcherPriority.Loaded)` to ensure visual tree is complete

### Error Handling
- All service methods return `Result<T>` with `IsSuccess`/`IsFailure` properties
- ViewModel checks `Result.IsFailure` and throws exceptions for UI error display
- Global exception handlers (`AppDomain.UnhandledException`, `Dispatcher.UnhandledException`) catch unhandled errors
- Errors displayed via `MessageBox` and status bar

## Testing Status

**Manual Testing:**
- ✅ Imported 345-row JSON file with nested `data` root node
- ✅ Column headers display actual JSON property names
- ✅ Sort buttons (▲/▼) functional
- ✅ Filter textboxes functional
- ✅ Export preserves filtered/sorted data
- ✅ Error messages display in UI

**Automated Testing:**
- ❌ No unit tests implemented
- ❌ No integration tests implemented
- ❌ No property-based tests implemented
- ❌ No performance benchmarks implemented

## Future Work

The following tasks are defined in the spec but not implemented:

- Property-based tests for round-trip consistency (CSV, JSON, XLSX, XML, YAML)
- Unit tests for parser edge cases (empty files, malformed data)
- Property tests for filter/sort correctness
- Performance benchmarks with BenchmarkDotNet
- End-to-end integration tests

See `.kiro/specs/data-import-export-viewer/tasks.md` for complete task list.

## Project Status

**Current State:** Functional MVP with core features implemented

**Completed:**
- All 5 file format parsers and exporters
- Sort and filter UI with column headers
- JSON nested data support
- Error handling with UI feedback
- Type inference
- Virtualized DataGrid

**Not Completed:**
- Automated tests
- Performance benchmarks
- Advanced filtering (AND/OR logic)
- Multi-column sort
- Column reordering

---

**Note:** This is a development project. Performance characteristics, memory usage, and scalability limits have not been formally measured or validated.


## License

This project is licensed under the MIT License - see the [LICENSE.txt](LICENSE.txt) file for details.

## Acknowledgments

- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) - MVVM framework
- [DocumentFormat.OpenXml](https://github.com/OfficeDev/Open-XML-SDK) - XLSX support
- [YamlDotNet](https://github.com/aaubry/YamlDotNet) - YAML support