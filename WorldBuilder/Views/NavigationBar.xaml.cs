using System.Windows;
using System.Windows.Controls;

namespace WorldBuilder.Views;

/// <summary>
/// Navigation Bar component for consistent navigation across all tabs
/// </summary>
public partial class NavigationBar : UserControl
{
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public NavigationBar()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets the active tab by highlighting the corresponding navigation button
    /// </summary>
    public void SetActiveTab(int tabIndex)
    {
        // Reset all buttons to default style
        ResetButtonStyle(NavMainWriting);
        ResetButtonStyle(NavCharacters);
        ResetButtonStyle(NavPlotOutline);
        ResetButtonStyle(NavSettings);

        // Highlight the active button
        Button? activeButton = tabIndex switch
        {
            0 => NavMainWriting,
            1 => NavCharacters,
            2 => NavPlotOutline,
            3 => NavSettings,
            _ => null
        };

        if (activeButton != null)
        {
            SetActiveButtonStyle(activeButton);
        }
    }

    private void ResetButtonStyle(Button button)
    {
        button.Background = System.Windows.Media.Brushes.Transparent;
        button.Foreground = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#586069"));
        button.FontWeight = FontWeights.Normal;
    }

    private void SetActiveButtonStyle(Button button)
    {
        button.Background = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6A5ACD"));
        button.Foreground = System.Windows.Media.Brushes.White;
        button.FontWeight = FontWeights.SemiBold;
    }

    private void BackToDashboard_Click(object sender, RoutedEventArgs e)
    {
        // Disable the button immediately to prevent multiple clicks
        BackToDashboardButton.IsEnabled = false;
        NavigateToDashboard?.Invoke(this, EventArgs.Empty);
    }

    private void NavTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string tabIndex)
        {
            NavigateToTab?.Invoke(this, new TabNavigationEventArgs(int.Parse(tabIndex)));
        }
    }

    private void BookInfo_Click(object sender, RoutedEventArgs e)
    {
        ShowBookInfo?.Invoke(this, EventArgs.Empty);
    }
}

public class TabNavigationEventArgs : EventArgs
{
    public int TabIndex { get; }

    public TabNavigationEventArgs(int tabIndex)
    {
        TabIndex = tabIndex;
    }
}


