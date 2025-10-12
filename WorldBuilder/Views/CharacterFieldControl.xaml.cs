using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace WorldBuilder.Views;

/// <summary>
/// Reusable control for character field sections
/// </summary>
public partial class CharacterFieldControl : UserControl
{
    public static readonly DependencyProperty SectionTitleProperty =
        DependencyProperty.Register(nameof(SectionTitle), typeof(string), typeof(CharacterFieldControl),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SectionIconProperty =
        DependencyProperty.Register(nameof(SectionIcon), typeof(PackIconKind), typeof(CharacterFieldControl),
            new PropertyMetadata(PackIconKind.InformationOutline));

    public new static readonly DependencyProperty ContentProperty =
        DependencyProperty.Register(nameof(Content), typeof(UIElement), typeof(CharacterFieldControl),
            new PropertyMetadata(null, OnContentChanged));

    public string SectionTitle
    {
        get => (string)GetValue(SectionTitleProperty);
        set => SetValue(SectionTitleProperty, value);
    }

    public PackIconKind SectionIcon
    {
        get => (PackIconKind)GetValue(SectionIconProperty);
        set => SetValue(SectionIconProperty, value);
    }

    public new UIElement Content
    {
        get => (UIElement)GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    public CharacterFieldControl()
    {
        InitializeComponent();
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CharacterFieldControl control && e.NewValue is UIElement element)
        {
            control.ContentPresenter.Content = element;
        }
    }
}

