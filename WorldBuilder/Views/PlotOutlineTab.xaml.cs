using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Plot Outline Tab for managing plot points
/// </summary>
public partial class PlotOutlineTab : UserControl
{
    private readonly ObservableCollection<PlotPoint> _plotPoints = new();
    private bool _isUpdatingPlotPoint = false;

    public event EventHandler? DataChanged;

    public PlotOutlineTab()
    {
        InitializeComponent();
        PlotPointListBox.ItemsSource = _plotPoints;
    }

    public void LoadPlotPoints(List<PlotPoint> plotPoints)
    {
        _plotPoints.Clear();
        foreach (var plotPoint in plotPoints)
        {
            _plotPoints.Add(plotPoint);
        }
    }

    public List<PlotPoint> GetPlotPoints()
    {
        return _plotPoints.ToList();
    }

    #region Plot Point Methods

    private void AddPlotPoint_Click(object sender, RoutedEventArgs e)
    {
        var newPlotPoint = new PlotPoint { Title = "New Plot Point" };
        _plotPoints.Add(newPlotPoint);
        PlotPointListBox.SelectedItem = newPlotPoint;
        OnDataChanged();
    }

    private void DeletePlotPoint_Click(object sender, RoutedEventArgs e)
    {
        if (PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            _plotPoints.Remove(plotPoint);
            PlotPointTitleTextBox.Clear();
            PlotPointDescriptionTextBox.Clear();
            OnDataChanged();
        }
    }

    private void PlotPointListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            _isUpdatingPlotPoint = true;
            PlotPointTitleTextBox.Text = plotPoint.Title;
            PlotPointDescriptionTextBox.Text = plotPoint.Description;
            _isUpdatingPlotPoint = false;
        }
        else
        {
            PlotPointTitleTextBox.Clear();
            PlotPointDescriptionTextBox.Clear();
        }
    }

    private void PlotPointTitle_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingPlotPoint && PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            plotPoint.Title = PlotPointTitleTextBox.Text;
            OnDataChanged();
        }
    }

    private void PlotPointDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingPlotPoint && PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            plotPoint.Description = PlotPointDescriptionTextBox.Text;
            OnDataChanged();
        }
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

