using System.Windows;
using System.Windows.Controls;

namespace WorldBuilder.Views;

/// <summary>
/// Reusable text field control for character data
/// </summary>
public partial class CharacterTextField : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(CharacterTextField),
            new PropertyMetadata(string.Empty, OnTextChanged));

    public static readonly DependencyProperty HintProperty =
        DependencyProperty.Register(nameof(Hint), typeof(string), typeof(CharacterTextField),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TextMinHeightProperty =
        DependencyProperty.Register(nameof(TextMinHeight), typeof(double), typeof(CharacterTextField),
            new PropertyMetadata(140.0));

    public static readonly DependencyProperty TextMaxHeightProperty =
        DependencyProperty.Register(nameof(TextMaxHeight), typeof(double), typeof(CharacterTextField),
            new PropertyMetadata(250.0));

    public static readonly DependencyProperty IsSingleLineProperty =
        DependencyProperty.Register(nameof(IsSingleLine), typeof(bool), typeof(CharacterTextField),
            new PropertyMetadata(false, OnIsSingleLineChanged));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Hint
    {
        get => (string)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    public double TextMinHeight
    {
        get => (double)GetValue(TextMinHeightProperty);
        set => SetValue(TextMinHeightProperty, value);
    }

    public double TextMaxHeight
    {
        get => (double)GetValue(TextMaxHeightProperty);
        set => SetValue(TextMaxHeightProperty, value);
    }

    public bool IsSingleLine
    {
        get => (bool)GetValue(IsSingleLineProperty);
        set => SetValue(IsSingleLineProperty, value);
    }

    public event TextChangedEventHandler? TextChanged;

    public CharacterTextField()
    {
        InitializeComponent();
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Text property changed
    }

    private static void OnIsSingleLineChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CharacterTextField control)
        {
            if ((bool)e.NewValue)
            {
                control.MainTextBox.AcceptsReturn = false;
                control.MainTextBox.TextWrapping = TextWrapping.NoWrap;
                control.MainTextBox.Height = 40;
                control.MainTextBox.MinHeight = 40;
                control.MainTextBox.MaxHeight = 40;
                control.MainTextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            }
            else
            {
                control.MainTextBox.AcceptsReturn = true;
                control.MainTextBox.TextWrapping = TextWrapping.Wrap;
                control.MainTextBox.Height = double.NaN;
                control.MainTextBox.MinHeight = control.TextMinHeight;
                control.MainTextBox.MaxHeight = control.TextMaxHeight;
                control.MainTextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
        }
    }

    private void MainTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        Text = MainTextBox.Text;
        TextChanged?.Invoke(this, e);
    }
}

