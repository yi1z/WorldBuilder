using System.Configuration;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WorldBuilder;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll")]
    static extern bool FreeConsole();

    public App()
    {
        // Attach to parent console (the terminal running dotnet run)
        // -1 means attach to parent process console
        if (!AttachConsole(-1))
        {
            // If attachment fails, try to allocate a new console
            // This happens when running the exe directly (not via dotnet run)
            // In that case, we'll just skip console output
        }
        else
        {
            Console.WriteLine("WorldBuilder started - Console attached");
        }
        
        // Reduce tooltip delay for faster tooltips
        ToolTipService.InitialShowDelayProperty.OverrideMetadata(
            typeof(DependencyObject),
            new FrameworkPropertyMetadata(200)); // 200ms instead of default 1000ms
        
        // Add global exception handlers
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Console.WriteLine("Dispatcher Unhandled Exception");
        HandleException(e.Exception, "Dispatcher Unhandled Exception");
        // e.Handled = true; // Prevent app from crashing
    }

    private void CurrentDomain_UnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            HandleException(ex, "Unhandled Exception");
        }
    }

    private void HandleException(Exception ex, string source)
    {
        string errorMessage = $"An error occurred: {source}\n\n";
        errorMessage += $"Message: {ex.Message}\n\n";
        errorMessage += $"Stack Trace:\n{ex.StackTrace}";

        // // Print to console (visible in debug output)
        // System.Diagnostics.Debug.WriteLine("========================================");
        // System.Diagnostics.Debug.WriteLine($"ERROR: {source}");
        // System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
        // System.Diagnostics.Debug.WriteLine($"Stack Trace:\n{ex.StackTrace}");
        // System.Diagnostics.Debug.WriteLine("========================================");

        // Also print to console for command line
        Console.WriteLine("========================================");
        Console.WriteLine($"ERROR: {source}");
        Console.WriteLine($"Message: {ex.Message}");
        Console.WriteLine($"Stack Trace:\n{ex.StackTrace}");
        Console.WriteLine("========================================");

        // Log to file
        // LogExceptionToFile(ex, source);

        // Show message box
        MessageBox.Show(errorMessage, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void LogExceptionToFile(Exception ex, string source)
    {
        try
        {
            string logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WorldBuilder",
                "Logs");

            Directory.CreateDirectory(logDirectory);

            string logFile = Path.Combine(logDirectory, $"error_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

            using (StreamWriter writer = new StreamWriter(logFile))
            {
                writer.WriteLine($"Error occurred at: {DateTime.Now}");
                writer.WriteLine($"Source: {source}");
                writer.WriteLine($"Exception Type: {ex.GetType().FullName}");
                writer.WriteLine($"Message: {ex.Message}");
                writer.WriteLine($"Stack Trace:\n{ex.StackTrace}");
                
                if (ex.InnerException != null)
                {
                    writer.WriteLine($"\nInner Exception:");
                    writer.WriteLine($"Message: {ex.InnerException.Message}");
                    writer.WriteLine($"Stack Trace:\n{ex.InnerException.StackTrace}");
                }
            }
        }
        catch
        {
            // Ignore logging errors
        }
    }
}

