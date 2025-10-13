using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Custom adorner that displays a visual representation of the item being dragged
/// </summary>
public class DragAdorner : Adorner
{
    private readonly UIElement _child;
    private double _offsetLeft;
    private double _offsetTop;

    public DragAdorner(UIElement adornedElement, object dataContext) : base(adornedElement)
    {
        // Create a visual representation of the item being dragged
        var border = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(100, 149, 237)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8),
            Opacity = 0.8
        };

        var stackPanel = new StackPanel { Orientation = Orientation.Horizontal };

        // Add icon
        var icon = new System.Windows.Controls.TextBlock
        {
            Text = dataContext switch
            {
                CharacterFolder => "📁",
                Chapter => "📄",
                _ => "👤"
            },
            FontSize = 16,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        // Add name
        var nameText = new System.Windows.Controls.TextBlock
        {
            Text = dataContext switch
            {
                CharacterFolder folder => folder.Name,
                Chapter chapter => chapter.Title,
                Character character => character.Name,
                _ => string.Empty
            },
            FontSize = 14,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };

        stackPanel.Children.Add(icon);
        stackPanel.Children.Add(nameText);
        border.Child = stackPanel;

        _child = border;
    }

    public void UpdatePosition(Point position)
    {
        _offsetLeft = position.X;
        _offsetTop = position.Y;
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        _child.Measure(constraint);
        return _child.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _child.Arrange(new Rect(finalSize));
        return finalSize;
    }

    protected override Visual GetVisualChild(int index)
    {
        return _child;
    }

    protected override int VisualChildrenCount => 1;

    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        var result = new GeneralTransformGroup();
        result.Children.Add(base.GetDesiredTransform(transform));
        result.Children.Add(new TranslateTransform(_offsetLeft, _offsetTop));
        return result;
    }
}

