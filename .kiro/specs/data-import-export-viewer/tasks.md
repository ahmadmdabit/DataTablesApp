# Implementation Plan: Data Import/Export Viewer

## Overview

This implementation plan breaks down the high-performance WPF data import/export viewer into incremental coding tasks. The approach prioritizes core functionality first (CSV/JSON), then adds remaining formats (XLSX, XML, YAML), and finally integrates UI components. Each task builds on previous work with checkpoints to validate progress.

## Tasks

- [x] 1. Set up project structure and domain models
  - Create .NET 10 WPF application project
  - Create domain layer with immutable record structs: DataTable, DataRow, ColumnMetadata, CellValue
  - Define CellType enum and Result<T> type
  - Add NuGet packages: CommunityToolkit.Mvvm, DocumentFormat.OpenXml, YamlDotNet
  - _Requirements: 6.5, 11.1, 11.2_

- [ ] 2. Implement CSV parser with streaming
  - [x] 2.1 Create CsvParser class with IAsyncEnumerable<DataRow> ParseAsync method
    - Use FileStream with async reading and 80KB buffer
    - Implement zero-allocation ParseCsvLine using Span<char> and ArrayPool
    - Handle CSV quote escaping and edge cases
    - _Requirements: 1.1, 7.1_
  
  - [ ]* 2.2 Write property test for CSV round-trip consistency
    - **Property 1: CSV Round-Trip Consistency**
    - **Validates: Requirements 1.1, 5.1**
  
  - [ ]* 2.3 Write unit tests for CSV parser edge cases
    - Test empty files, single row, single column
    - Test quoted fields with commas and newlines
    - Test malformed CSV (unclosed quotes)
    - _Requirements: 1.7_

- [ ] 3. Implement JSON parser with streaming
  - [x] 3.1 Create JsonParser class with streaming API
    - Use System.Text.Json with JsonDocument.ParseAsync
    - Parse JSON arrays of objects into DataRow structures
    - Handle type inference from JSON value kinds
    - _Requirements: 1.2, 7.2_
  
  - [ ]* 3.2 Write property test for JSON round-trip consistency
    - **Property 2: JSON Round-Trip Consistency**
    - **Validates: Requirements 1.2, 5.2**
  
  - [ ]* 3.3 Write unit tests for JSON parser error handling
    - Test invalid JSON syntax
    - Test non-array root elements
    - _Requirements: 1.7, 12.2_

- [ ] 4. Implement CSV and JSON exporters
  - [x] 4.1 Create CsvExporter class
    - Implement async ExportAsync with StreamWriter
    - Handle CSV escaping for special characters
    - _Requirements: 5.1_
  
  - [x] 4.2 Create JsonExporter class
    - Use System.Text.Json with Utf8JsonWriter
    - Write DataTable as JSON array of objects
    - _Requirements: 5.2_
  
  - [ ]* 4.3 Verify round-trip properties pass for CSV and JSON
    - Run property tests from tasks 2.2 and 3.2
    - _Requirements: 1.1, 1.2, 5.1, 5.2_

- [ ] 5. Implement type inference service
  - [x] 5.1 Create TypeInferenceService class
    - Implement InferColumnType method sampling first 100 rows
    - Detect Integer, Decimal, Boolean, DateTime, and String types
    - Build column metadata from inferred types
    - _Requirements: 1.6_
  
  - [ ]* 5.2 Write property test for type inference correctness
    - **Property 6: Type Inference Correctness**
    - **Validates: Requirements 1.6**
  
  - [ ]* 5.3 Write unit tests for type inference edge cases
    - Test homogeneous columns (all integers, all dates)
    - Test mixed type columns (default to string)
    - Test null values
    - _Requirements: 1.6_

- [ ] 6. Checkpoint - Verify CSV/JSON import and export
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 7. Implement XLSX parser with streaming
  - [x] 7.1 Create XlsxParser class using OpenXmlReader
    - Use streaming mode to minimize memory usage
    - Parse rows with shared string table lookup
    - Infer types from cell formats
    - _Requirements: 1.3, 7.3_
  
  - [ ]* 7.2 Write property test for XLSX round-trip consistency
    - **Property 3: XLSX Round-Trip Consistency**
    - **Validates: Requirements 1.3, 5.3**

- [ ] 8. Implement XML parser with streaming
  - [x] 8.1 Create XmlParser class using XmlReader
    - Use streaming mode for memory efficiency
    - Parse XML table structure into DataRow
    - Handle XML parsing errors
    - _Requirements: 1.4, 7.4_
  
  - [ ]* 8.2 Write property test for XML round-trip consistency
    - **Property 4: XML Round-Trip Consistency**
    - **Validates: Requirements 1.4, 5.4**

- [ ] 9. Implement YAML parser
  - [x] 9.1 Create YamlParser class using YamlDotNet
    - Configure YamlDotNet for optimal performance
    - Parse YAML documents into DataRow structures
    - _Requirements: 1.5, 7.5_
  
  - [ ]* 9.2 Write property test for YAML round-trip consistency
    - **Property 5: YAML Round-Trip Consistency**
    - **Validates: Requirements 1.5, 5.5**

- [ ] 10. Implement XLSX, XML, and YAML exporters
  - [x] 10.1 Create XlsxExporter using DocumentFormat.OpenXml
    - Write DataTable to XLSX with proper cell formatting
    - _Requirements: 5.3_
  
  - [x] 10.2 Create XmlExporter using XmlWriter
    - Write DataTable as XML with proper structure
    - _Requirements: 5.4_
  
  - [x] 10.3 Create YamlExporter using YamlDotNet
    - Write DataTable as YAML document
    - _Requirements: 5.5_

- [ ] 11. Implement application services
  - [x] 11.1 Create IDataImportService interface and implementation
    - Implement ImportAsync returning IAsyncEnumerable<DataRow>
    - Implement ImportFullAsync materializing complete DataTable
    - Add format detection from file extension
    - Integrate all parsers (CSV, JSON, XLSX, XML, YAML)
    - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5_
  
  - [x] 11.2 Create IDataExportService interface and implementation
    - Implement ExportAsync for all formats
    - Integrate all exporters
    - _Requirements: 5.1, 5.2, 5.3, 5.4, 5.5_
  
  - [ ]* 11.3 Write property tests for error handling
    - **Property 7: Malformed Data Error Reporting**
    - **Property 8: File Access Error Reporting**
    - **Property 9: Export Error Reporting**
    - **Property 10: Error Logging**
    - **Validates: Requirements 1.7, 12.1, 12.3, 12.4**

- [ ] 12. Implement filter and sort services
  - [x] 12.1 Create IFilterService interface and implementation
    - Implement ApplyFilter method with predicate support
    - Support multiple filter composition (AND logic)
    - _Requirements: 3.1, 3.2_
  
  - [x] 12.2 Create ISortService interface and implementation
    - Implement Sort method with ascending/descending support
    - Preserve immutability by returning new ImmutableArray
    - _Requirements: 4.1, 4.2_
  
  - [ ]* 12.3 Write property tests for filter correctness
    - **Property 13: Single Filter Correctness**
    - **Property 14: Multiple Filter Composition**
    - **Property 15: Filter Removal Inverse**
    - **Validates: Requirements 3.1, 3.2, 3.3**
  
  - [ ]* 12.4 Write property tests for sort correctness
    - **Property 16: Ascending Sort Correctness**
    - **Property 17: Descending Sort Correctness**
    - **Property 18: Sort Preserves Filter**
    - **Validates: Requirements 4.1, 4.2, 4.3**

- [ ] 13. Checkpoint - Verify all parsers, exporters, and services
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 14. Implement WPF MainViewModel with MVVM
  - [x] 14.1 Create MainViewModel using CommunityToolkit.Mvvm
    - Add ObservableProperty attributes for CurrentData, DisplayedRows, IsLoading
    - Inject IDataImportService, IDataExportService, IFilterService, ISortService
    - _Requirements: 10.2_
  
  - [x] 14.2 Implement ImportFileAsync command
    - Load file asynchronously without blocking UI
    - Marshal to UI thread once for DisplayedRows update
    - Handle errors with Result<T> pattern
    - _Requirements: 9.1, 2.1_
  
  - [x] 14.3 Implement ExportFileAsync command
    - Export currently displayed data (respecting filters/sorting)
    - Execute asynchronously
    - _Requirements: 9.2, 5.6, 5.7_
  
  - [x] 14.4 Implement ApplyFilter command
    - Update DisplayedRows based on filter predicate
    - _Requirements: 3.1, 3.2_
  
  - [x] 14.5 Implement ApplySort command
    - Update DisplayedRows based on sort parameters
    - _Requirements: 4.1, 4.2_
  
  - [ ]* 14.6 Write property tests for async execution
    - **Property 21: Import Operations Are Non-Blocking**
    - **Property 22: Export Operations Are Non-Blocking**
    - **Validates: Requirements 9.1, 9.2**
  
  - [ ]* 14.7 Write property tests for export respecting view state
    - **Property 19: Export Respects Active Filters**
    - **Property 20: Export Respects Sort Order**
    - **Validates: Requirements 5.6, 5.7**

- [x] 15. Create DataRowViewModel wrapper
  - Create lightweight DataRowViewModel class
  - Wrap DataRow with ObservableCollection<object?> for cells
  - _Requirements: 2.1_

- [ ] 16. Implement MainWindow XAML with virtualized DataGrid
  - [x] 16.1 Create MainWindow.xaml with DataGrid
    - Configure DataGrid with EnableRowVirtualization="True"
    - Set VirtualizingPanel.VirtualizationMode="Recycling"
    - Set IsReadOnly="True"
    - Bind ItemsSource to DisplayedRows
    - _Requirements: 2.2, 2.4_
  
  - [x] 16.2 Add column header template with sort/filter buttons
    - Create custom DataGridColumnHeader style
    - Add sort button bound to ApplySortCommand
    - Add filter UI elements
    - _Requirements: 3.1, 4.1_
  
  - [x] 16.3 Add file import/export UI controls
    - Add menu or toolbar with Import and Export buttons
    - Add file dialogs for file selection
    - Add loading indicator bound to IsLoading
    - _Requirements: 1.1, 5.1_
  
  - [x]* 16.4 Write unit tests for UI configuration
    - Verify DataGrid IsReadOnly is true
    - Verify virtualization is enabled
    - **Property 11: Complete Data Display**
    - **Property 12: Virtualization Behavior**
    - **Validates: Requirements 2.1, 2.2, 2.4**

- [ ] 17. Wire dependency injection and application startup
  - [x] 17.1 Configure dependency injection container
    - Register all services (import, export, filter, sort)
    - Register parsers and exporters
    - Register MainViewModel
    - _Requirements: All_
  
  - [x] 17.2 Update App.xaml.cs with service configuration
    - Initialize DI container on startup
    - Resolve MainWindow with injected MainViewModel
    - _Requirements: All_

- [x] 18. Implement error display UI
  - Add status bar for transient error messages
  - Add modal dialog for critical errors
  - Bind error messages from ViewModel
  - _Requirements: 12.1, 12.2, 12.3_

- [ ] 19. Checkpoint - End-to-end integration test
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 20. Set up performance benchmarks with BenchmarkDotNet
  - [ ] 20.1 Create ImportBenchmarks class
    - Benchmark importing 10,000 rows (target: <100ms, <10MB)
    - Benchmark importing 1,000 rows (target: <1KB allocation)
    - _Requirements: 6.1, 6.2, 8.1_
  
  - [ ] 20.2 Create ExportBenchmarks class
    - Benchmark exporting 10,000 rows for each format
    - _Requirements: 5.1, 5.2, 5.3, 5.4, 5.5_
  
  - [ ] 20.3 Create UiBenchmarks class
    - Benchmark DataGrid initial render (target: <50ms)
    - Benchmark filter operation on 10,000 rows
    - Benchmark sort operation on 10,000 rows
    - _Requirements: 8.2, 3.4, 4.4_
  
  - [ ]* 20.4 Run benchmarks and validate performance budgets
    - Verify all benchmarks meet performance targets
    - Document any regressions
    - _Requirements: 6.1, 6.2, 8.1, 8.2_

- [ ] 21. Final checkpoint - Complete validation
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 22. Implement custom JSON data root node support
  - [x] 22.1 Update JsonParser to support dataRootNode parameter
    - Add optional dataRootNode parameter to ParseAsync method
    - Implement NavigateToRootNode method for dot-notation path navigation
    - Handle missing paths with descriptive error messages
    - Handle non-array data at root node with descriptive error messages
    - _Requirements: 13.1, 13.2, 13.3, 13.4, 13.6_
  
  - [x] 22.2 Update IDataImportService interface
    - Add dataRootNode parameter to ImportAsync and ImportFullAsync methods
    - _Requirements: 13.1, 13.2_
  
  - [x] 22.3 Update DataImportService implementation
    - Pass dataRootNode parameter to JsonParser
    - Handle errors from invalid root node paths
    - _Requirements: 13.1, 13.2, 13.3, 13.4_
  
  - [x] 22.4 Update MainViewModel to support data root node input
    - Add DataRootNode ObservableProperty
    - Update ImportFileAsync to accept and pass dataRootNode
    - Display dataRootNode in UI for reference
    - _Requirements: 13.1, 13.7_
  
  - [x] 22.5 Update MainWindow UI to accept data root node input
    - Add TextBox for entering data root node path
    - Add label "Data Root Node (e.g., Details.Data)"
    - Pass value to ImportFileAsync
    - _Requirements: 13.1, 13.7_
  
  - [ ]* 22.6 Write property test for data root node navigation
    - **Property 23: Data Root Node Navigation Correctness**
    - Test nested path navigation with dot-notation
    - Test error handling for missing paths
    - Test error handling for non-array data
    - **Validates: Requirements 13.1, 13.2, 13.3, 13.4, 13.6**

## Notes

- Tasks marked with `*` are optional and can be skipped for faster MVP
- Each task references specific requirements for traceability
- Checkpoints ensure incremental validation
- Property tests validate universal correctness properties
- Unit tests validate specific examples and edge cases
- Benchmarks validate performance budgets
