using System;
using System.Configuration;
using System.Data;
using System.Windows;

namespace DataTablesApp
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Initialize main window with view model
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
    }
}