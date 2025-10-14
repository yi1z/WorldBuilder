using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WorldBuilder.Views;

public partial class WritingToolbar : UserControl
{
    public event EventHandler? BoldClicked;
    public event EventHandler? ItalicClicked;
    public event EventHandler? UnderlineClicked;
    public event EventHandler? InsertDividerClicked;
    public event EventHandler? InsertHorizontalLineClicked;
    public event EventHandler? AutoFormatClicked;
    public event EventHandler<FontFamily>? FontFamilyChanged;
    public event EventHandler<int>? FontSizeChanged;

    public WritingToolbar()
    {
        InitializeComponent();
        
        BoldButton.Click += (s, e) => BoldClicked?.Invoke(this, EventArgs.Empty);
        ItalicButton.Click += (s, e) => ItalicClicked?.Invoke(this, EventArgs.Empty);
        UnderlineButton.Click += (s, e) => UnderlineClicked?.Invoke(this, EventArgs.Empty);
        InsertDividerButton.Click += (s, e) => InsertDividerClicked?.Invoke(this, EventArgs.Empty);
        InsertHorizontalLineButton.Click += (s, e) => InsertHorizontalLineClicked?.Invoke(this, EventArgs.Empty);
        AutoFormatButton.Click += (s, e) => AutoFormatClicked?.Invoke(this, EventArgs.Empty);
        
        FontFamilyComboBox.SelectionChanged += FontFamily_Changed;
        FontSizeComboBox.SelectionChanged += FontSize_Changed;
    }

    private void FontFamily_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (FontFamilyComboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Content is string fontName)
        {
            FontFamilyChanged?.Invoke(this, new FontFamily(fontName));
        }
    }

    private void FontSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (FontSizeComboBox.SelectedItem is ComboBoxItem selectedItem && 
            selectedItem.Content is string sizeText && 
            int.TryParse(sizeText, out int fontSize))
        {
            FontSizeChanged?.Invoke(this, fontSize);
        }
    }
}

