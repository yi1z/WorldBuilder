using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace WorldBuilder;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public App()
    {
        // Reduce tooltip delay for faster tooltips
        ToolTipService.InitialShowDelayProperty.OverrideMetadata(
            typeof(DependencyObject),
            new FrameworkPropertyMetadata(200)); // 200ms instead of default 1000ms
    }
}

