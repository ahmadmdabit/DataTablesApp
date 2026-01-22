using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using DataTablesApp.Presentation;

namespace DataTablesApp
{
    public partial class MainWindow : Window
    {
        private MainViewModel viewModel;

        public MainWindow()
        {
            InitializeComponent();
            viewModel = new MainViewModel();
            DataContext = viewModel;
            
            ImportButton.Click += ImportButton_Click;
            ExportButton.Click += ExportButton_Click;
            DataGrid.ItemsSource = viewModel.DisplayedRowsData;
            
            // Bind DataRootNodeTextBox to ViewModel
            var binding = new System.Windows.Data.Binding("DataRootNode")
            {
                Source = viewModel,
                Mode = System.Windows.Data.BindingMode.TwoWay,
                UpdateSourceTrigger = System.Windows.Data.UpdateSourceTrigger.PropertyChanged
            };
            DataRootNodeTextBox.SetBinding(TextBox.TextProperty, binding);
            
            // Handle unhandled exceptions
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            Dispatcher.UnhandledException += Dispatcher_UnhandledException;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            ShowError($"Unhandled Exception: {ex?.Message}");
        }

        private void Dispatcher_UnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            ShowError($"Error: {e.Exception.Message}");
            e.Handled = true;
        }

        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "All Supported|*.csv;*.json;*.xlsx;*.xml;*.yaml;*.yml|CSV Files|*.csv|JSON Files|*.json|Excel Files|*.xlsx|XML Files|*.xml|YAML Files|*.yaml;*.yml",
                Title = "Import Data File"
            };

            if (dialog.ShowDialog() == true)
            {
                StatusText.Text = "Importing...";
                LoadingProgress.Visibility = Visibility.Visible;
                ImportButton.IsEnabled = false;
                
                try
                {
                    await viewModel.ImportFileAsync(dialog.FileName);
                    GenerateDataGridColumns();
                    RowCountText.Text = $"Rows: {viewModel.DisplayedRowsData.Count}";
                    StatusText.Text = "Import completed successfully";
                }
                catch (Exception ex)
                {
                    ShowError($"Import failed: {ex.Message}");
                    StatusText.Text = $"Error: {ex.Message}";
                }
                finally
                {
                    LoadingProgress.Visibility = Visibility.Collapsed;
                    ImportButton.IsEnabled = true;
                }
            }
        }
        
        private void GenerateDataGridColumns()
        {
            DataGrid.Columns.Clear();
            
            if (viewModel.CurrentData == null || viewModel.CurrentData.Value.Columns.Length == 0)
                return;
            
            var headerStyle = (Style)FindResource("ColumnHeaderStyle");
            
            for (int i = 0; i < viewModel.CurrentData.Value.Columns.Length; i++)
            {
                var column = viewModel.CurrentData.Value.Columns[i];
                
                var dataGridColumn = new DataGridTextColumn
                {
                    Header = column.Name,
                    HeaderStyle = headerStyle,
                    Binding = new System.Windows.Data.Binding($"[{column.Name}]")
                    {
                        Mode = System.Windows.Data.BindingMode.OneWay
                    }
                };
                
                DataGrid.Columns.Add(dataGridColumn);
            }
            
            // Wire up header button events after visual tree is complete
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                WireAllColumnHeaderEvents();
            }));
        }
        
        private void WireAllColumnHeaderEvents()
        {
            for (int i = 0; i < DataGrid.Columns.Count; i++)
            {
                var columnIndex = i;
                var column = DataGrid.Columns[i];
                var header = FindColumnHeader(column);
                
                if (header == null)
                    continue;
                
                // Find buttons in header template
                var sortAscButton = FindVisualChild<Button>(header, "SortAscButton");
                var sortDescButton = FindVisualChild<Button>(header, "SortDescButton");
                var filterTextBox = FindVisualChild<TextBox>(header, "FilterTextBox");
                var applyFilterButton = FindVisualChild<Button>(header, "ApplyFilterButton");
                
                // Wire sort buttons
                if (sortAscButton != null)
                {
                    sortAscButton.Click += (s, e) => ApplySort(columnIndex, DataTablesApp.Domain.SortDirection.Ascending);
                }
                
                if (sortDescButton != null)
                {
                    sortDescButton.Click += (s, e) => ApplySort(columnIndex, DataTablesApp.Domain.SortDirection.Descending);
                }
                
                // Wire filter button
                if (applyFilterButton != null && filterTextBox != null)
                {
                    applyFilterButton.Click += (s, e) =>
                    {
                        var filterText = filterTextBox.Text;
                        if (!string.IsNullOrWhiteSpace(filterText))
                        {
                            ApplyFilter(columnIndex, filterText);
                        }
                    };
                    
                    // Also apply filter on Enter key
                    filterTextBox.KeyDown += (s, e) =>
                    {
                        if (e.Key == System.Windows.Input.Key.Enter)
                        {
                            var filterText = filterTextBox.Text;
                            if (!string.IsNullOrWhiteSpace(filterText))
                            {
                                ApplyFilter(columnIndex, filterText);
                            }
                        }
                    };
                }
            }
        }
        
        private DataGridColumnHeader? FindColumnHeader(DataGridColumn column)
        {
            // Find all column headers in the visual tree
            var headers = FindVisualChildren<DataGridColumnHeader>(DataGrid);
            
            foreach (var header in headers)
            {
                if (header.Column == column)
                {
                    return header;
                }
            }
            
            return null;
        }
        
        private IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null)
                yield break;
            
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                
                if (child is T typedChild)
                {
                    yield return typedChild;
                }
                
                foreach (var descendant in FindVisualChildren<T>(child))
                {
                    yield return descendant;
                }
            }
        }
        
        private T? FindVisualChild<T>(DependencyObject parent, string name = "") where T : DependencyObject
        {
            if (parent == null)
                return null;
            
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                
                if (child is T typedChild)
                {
                    if (string.IsNullOrEmpty(name) || (child is FrameworkElement fe && fe.Name == name))
                    {
                        return typedChild;
                    }
                }
                
                var result = FindVisualChild<T>(child, name);
                if (result != null)
                    return result;
            }
            
            return null;
        }
        
        private void ApplySort(int columnIndex, DataTablesApp.Domain.SortDirection direction)
        {
            try
            {
                var parameters = new DataTablesApp.Presentation.SortParameters
                {
                    ColumnIndex = columnIndex,
                    Direction = direction
                };
                
                viewModel.ApplySortCommand.Execute(parameters);
                RowCountText.Text = $"Rows: {viewModel.DisplayedRowsData.Count}";
                StatusText.Text = $"Sorted by column {columnIndex + 1} ({direction})";
            }
            catch (Exception ex)
            {
                ShowError($"Sort failed: {ex.Message}");
            }
        }
        
        private void ApplyFilter(int columnIndex, string filterText)
        {
            try
            {
                // Create a predicate that checks if cell value contains the filter text
                Func<DataTablesApp.Domain.CellValue, bool> predicate = cell =>
                {
                    if (cell.Value == null)
                        return false;
                    
                    return cell.Value.ToString()?.Contains(filterText, StringComparison.OrdinalIgnoreCase) ?? false;
                };
                
                var parameters = new DataTablesApp.Presentation.FilterParameters
                {
                    ColumnIndex = columnIndex,
                    Predicate = predicate
                };
                
                viewModel.ApplyFilterCommand.Execute(parameters);
                RowCountText.Text = $"Rows: {viewModel.DisplayedRowsData.Count}";
                StatusText.Text = $"Filtered column {columnIndex + 1} by '{filterText}'";
            }
            catch (Exception ex)
            {
                ShowError($"Filter failed: {ex.Message}");
            }
        }

        private async void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (viewModel.CurrentData == null)
            {
                MessageBox.Show("No data to export. Please import a file first.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV Files|*.csv|JSON Files|*.json|Excel Files|*.xlsx|XML Files|*.xml|YAML Files|*.yaml",
                Title = "Export Data File"
            };

            if (dialog.ShowDialog() == true)
            {
                StatusText.Text = "Exporting...";
                LoadingProgress.Visibility = Visibility.Visible;
                ExportButton.IsEnabled = false;
                
                try
                {
                    await viewModel.ExportFileAsync(dialog.FileName);
                    StatusText.Text = "Export completed successfully";
                    MessageBox.Show("Data exported successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    ShowError($"Export failed: {ex.Message}");
                    StatusText.Text = $"Error: {ex.Message}";
                }
                finally
                {
                    LoadingProgress.Visibility = Visibility.Collapsed;
                    ExportButton.IsEnabled = false;
                }
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = message;
        }
    }
}