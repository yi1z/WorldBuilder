using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

public partial class ChapterEditor : UserControl
{
    private Chapter? _currentChapter = null;
    private bool _isUpdatingChapter = false;
    private bool _isFocusMode = false;

    public event EventHandler<string>? ChapterTitleChanged;
    public event EventHandler<string>? ChapterContentChanged;
    public event EventHandler<bool>? FocusModeToggled;

    public ChapterEditor()
    {
        InitializeComponent();
        
        ChapterTitleTextBox.TextChanged += ChapterTitle_TextChanged;
        MainWritingTextBox.TextChanged += ChapterContent_TextChanged;
        FocusModeToggle.Checked += FocusMode_Toggled;
        FocusModeToggle.Unchecked += FocusMode_Toggled;
    }

    public void LoadChapter(Chapter chapter)
    {
        _currentChapter = chapter;
        _isUpdatingChapter = true;

        EmptyStatePanel.Visibility = Visibility.Collapsed;
        ChapterHeaderPanel.Visibility = Visibility.Visible;
        
        var storyboard = new Storyboard();
        
        var fadeOut = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(150),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        
        Storyboard.SetTarget(fadeOut, WritingAreaContainer);
        Storyboard.SetTargetProperty(fadeOut, new PropertyPath(UIElement.OpacityProperty));
        storyboard.Children.Add(fadeOut);

        storyboard.Completed += (s, e) =>
        {
            ChapterTitleTextBox.Text = chapter.Title;
            SetRichTextContent(chapter.Content);
            ChapterTitleTextBox.IsEnabled = true;
            MainWritingTextBox.IsEnabled = true;
            
            var fadeIn = new Storyboard();
            var fadeInAnim = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            
            Storyboard.SetTarget(fadeInAnim, WritingAreaContainer);
            Storyboard.SetTargetProperty(fadeInAnim, new PropertyPath(UIElement.OpacityProperty));
            fadeIn.Children.Add(fadeInAnim);
            
            var slideIn = new DoubleAnimation
            {
                From = 20,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            
            Storyboard.SetTarget(slideIn, WritingAreaContainer);
            Storyboard.SetTargetProperty(slideIn, new PropertyPath("RenderTransform.X"));
            fadeIn.Children.Add(slideIn);
            
            fadeIn.Begin();
            _isUpdatingChapter = false;
        };

        storyboard.Begin();
    }

    public void ClearEditor()
    {
        _currentChapter = null;
        _isUpdatingChapter = true;
        
        ChapterTitleTextBox.Clear();
        MainWritingTextBox.Document.Blocks.Clear();
        ChapterTitleTextBox.IsEnabled = false;
        MainWritingTextBox.IsEnabled = false;
        
        ChapterHeaderPanel.Visibility = Visibility.Collapsed;
        EmptyStatePanel.Visibility = Visibility.Visible;
        
        _isUpdatingChapter = false;
    }

    public void UpdateEmptyState(bool hasVolumes, bool hasChapters)
    {
        if (_currentChapter == null)
        {
            EmptyStatePanel.Visibility = Visibility.Visible;
            ChapterHeaderPanel.Visibility = Visibility.Collapsed;
            
            if (!hasVolumes)
            {
                EmptyStateTitle.Text = "Ready to write your story?";
                EmptyStateMessage.Text = "Right-click in the sidebar to create volumes and chapters";
            }
            else if (!hasChapters)
            {
                EmptyStateTitle.Text = "Create your first chapter";
                EmptyStateMessage.Text = "Right-click on a volume in the sidebar to add chapters";
            }
            else
            {
                EmptyStateTitle.Text = "Select a chapter to start writing";
                EmptyStateMessage.Text = "Choose a chapter from the sidebar to begin or continue writing";
            }
        }
        else
        {
            EmptyStatePanel.Visibility = Visibility.Collapsed;
            ChapterHeaderPanel.Visibility = Visibility.Visible;
        }
    }

    public StatisticsPanel GetStatisticsPanel()
    {
        return StatisticsPanelControl;
    }

    public string GetRichTextContent()
    {
        TextRange textRange = new TextRange(
            MainWritingTextBox.Document.ContentStart,
            MainWritingTextBox.Document.ContentEnd);
        
        using (MemoryStream ms = new MemoryStream())
        {
            textRange.Save(ms, DataFormats.Xaml);
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }

    private void SetRichTextContent(string xamlContent)
    {
        if (string.IsNullOrWhiteSpace(xamlContent))
        {
            MainWritingTextBox.Document.Blocks.Clear();
            return;
        }

        try
        {
            byte[] byteArray = Encoding.UTF8.GetBytes(xamlContent);
            using (MemoryStream ms = new MemoryStream(byteArray))
            {
                TextRange textRange = new TextRange(
                    MainWritingTextBox.Document.ContentStart,
                    MainWritingTextBox.Document.ContentEnd);
                textRange.Load(ms, DataFormats.Xaml);
            }
        }
        catch
        {
            MainWritingTextBox.Document.Blocks.Clear();
            MainWritingTextBox.Document.Blocks.Add(new Paragraph(new Run(xamlContent)));
        }
    }

    private void ChapterTitle_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingChapter && _currentChapter != null)
        {
            var newTitle = ChapterTitleTextBox.Text;
            
            if (string.IsNullOrWhiteSpace(newTitle))
            {
                return;
            }
            
            if (_currentChapter.Title != newTitle)
            {
                _currentChapter.Title = newTitle;
                ChapterTitleChanged?.Invoke(this, newTitle);
            }
        }
    }

    private void ChapterContent_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingChapter && _currentChapter != null)
        {
            var content = GetRichTextContent();
            _currentChapter.Content = content;
            ChapterContentChanged?.Invoke(this, content);
        }
    }

    private void FocusMode_Toggled(object sender, RoutedEventArgs e)
    {
        _isFocusMode = FocusModeToggle.IsChecked == true;
        FocusModeToggled?.Invoke(this, _isFocusMode);
    }

    public void ToggleBold()
    {
        var selection = MainWritingTextBox.Selection;
        if (!selection.IsEmpty)
        {
            var currentWeight = selection.GetPropertyValue(TextElement.FontWeightProperty);
            var newWeight = (currentWeight != DependencyProperty.UnsetValue && 
                           (FontWeight)currentWeight == FontWeights.Bold) 
                           ? FontWeights.Normal : FontWeights.Bold;
            selection.ApplyPropertyValue(TextElement.FontWeightProperty, newWeight);
        }
        MainWritingTextBox.Focus();
    }

    public void ToggleItalic()
    {
        var selection = MainWritingTextBox.Selection;
        if (!selection.IsEmpty)
        {
            var currentStyle = selection.GetPropertyValue(TextElement.FontStyleProperty);
            var newStyle = (currentStyle != DependencyProperty.UnsetValue && 
                          (FontStyle)currentStyle == FontStyles.Italic) 
                          ? FontStyles.Normal : FontStyles.Italic;
            selection.ApplyPropertyValue(TextElement.FontStyleProperty, newStyle);
        }
        MainWritingTextBox.Focus();
    }

    public void ToggleUnderline()
    {
        var selection = MainWritingTextBox.Selection;
        if (!selection.IsEmpty)
        {
            var currentDecoration = selection.GetPropertyValue(Inline.TextDecorationsProperty);
            var newDecoration = (currentDecoration != DependencyProperty.UnsetValue && 
                               currentDecoration == TextDecorations.Underline) 
                               ? null : TextDecorations.Underline;
            selection.ApplyPropertyValue(Inline.TextDecorationsProperty, newDecoration);
        }
        MainWritingTextBox.Focus();
    }

    public void InsertTextAtCursor(string textToInsert)
    {
        if (_currentChapter == null) return;
        MainWritingTextBox.CaretPosition.InsertTextInRun(textToInsert);
        MainWritingTextBox.Focus();
    }

    public void SetFontFamily(FontFamily fontFamily)
    {
        MainWritingTextBox.FontFamily = fontFamily;
    }

    public void SetFontSize(int fontSize)
    {
        MainWritingTextBox.FontSize = fontSize;
    }

    public void HandleKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.B && 
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            ToggleBold();
        }
        else if (e.Key == System.Windows.Input.Key.I && 
                 (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            ToggleItalic();
        }
        else if (e.Key == System.Windows.Input.Key.U && 
                 (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            ToggleUnderline();
        }
    }
}

