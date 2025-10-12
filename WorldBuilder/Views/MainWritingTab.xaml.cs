using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Main Writing Tab for managing volumes, chapters, and writing content
/// </summary>
public partial class MainWritingTab : UserControl
{
    private readonly ObservableCollection<Volume> _volumes = new();
    private Chapter? _currentChapter = null;
    private bool _isUpdatingChapter = false;
    private bool _isFocusMode = false;

    public event EventHandler? DataChanged;

    public MainWritingTab()
    {
        InitializeComponent();
        StructureTreeView.ItemsSource = _volumes;
        UpdateEmptyState();
        UpdateStructureCount();
    }

    public void LoadVolumes(List<Volume> volumes)
    {
        _volumes.Clear();
        foreach (var volume in volumes)
        {
            _volumes.Add(volume);
        }
        UpdateEmptyState();
        UpdateStructureCount();
    }

    public List<Volume> GetVolumes()
    {
        return _volumes.ToList();
    }

    #region Volume and Chapter Methods

    private void AddVolume_Click(object sender, RoutedEventArgs e)
    {
        var newVolume = new Volume { Title = $"Volume {_volumes.Count + 1}" };
        _volumes.Add(newVolume);
        
        // Expand the newly added volume
        ExpandTreeViewItem(newVolume);
        UpdateEmptyState();
        UpdateStructureCount();
        OnDataChanged();
    }

    private void DeleteVolume_Click(object sender, RoutedEventArgs e)
    {
        var selectedItem = StructureTreeView.SelectedItem;
        
        if (selectedItem is Volume volume)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete '{volume.Title}' and all its chapters?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _volumes.Remove(volume);
                ClearChapterEditor();
                UpdateEmptyState();
                UpdateStructureCount();
                OnDataChanged();
            }
        }
    }

    private void AddChapter_Click(object sender, RoutedEventArgs e)
    {
        var selectedItem = StructureTreeView.SelectedItem;
        Volume? targetVolume = null;

        if (selectedItem is Volume volume)
        {
            targetVolume = volume;
        }
        else if (selectedItem is Chapter chapter)
        {
            // Find the parent volume
            targetVolume = FindParentVolume(chapter);
        }
        else if (_volumes.Count > 0)
        {
            // If nothing selected, add to the last volume
            targetVolume = _volumes[^1];
        }
        else
        {
            // No volumes exist, create one first
            var newVolume = new Volume { Title = "Volume 1" };
            _volumes.Add(newVolume);
            targetVolume = newVolume;
        }

        if (targetVolume != null)
        {
            var newChapter = new Chapter { Title = $"Chapter {targetVolume.Chapters.Count + 1}" };
            targetVolume.Chapters.Add(newChapter);
            
            // Expand the volume and select the new chapter
            ExpandTreeViewItem(targetVolume);
            SelectTreeViewItem(newChapter);
            UpdateEmptyState();
            UpdateStructureCount();
            OnDataChanged();
        }
    }

    private void DeleteChapter_Click(object sender, RoutedEventArgs e)
    {
        var selectedItem = StructureTreeView.SelectedItem;

        if (selectedItem is Chapter chapter)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete '{chapter.Title}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var parentVolume = FindParentVolume(chapter);
                if (parentVolume != null)
                {
                    parentVolume.Chapters.Remove(chapter);
                    if (_currentChapter == chapter)
                    {
                        ClearChapterEditor();
                    }
                    UpdateEmptyState();
                    UpdateStructureCount();
                    OnDataChanged();
                }
            }
        }
    }

    private void StructureTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is Chapter chapter)
        {
            LoadChapterWithAnimation(chapter);
        }
        else
        {
            // Volume selected or nothing selected
            ClearChapterEditor();
        }
    }

    private void ChapterTitle_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingChapter && _currentChapter != null)
        {
            _currentChapter.Title = ChapterTitleTextBox.Text;
            OnDataChanged();
        }
    }

    private void ChapterContent_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingChapter && _currentChapter != null)
        {
            _currentChapter.Content = MainWritingTextBox.Text;
            UpdateStatistics();
            OnDataChanged();
        }
    }

    private void LoadChapterWithAnimation(Chapter chapter)
    {
        _currentChapter = chapter;
        _isUpdatingChapter = true;

        // Hide empty state
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        
        // Animate the content change
        var storyboard = new Storyboard();
        
        // Fade out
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
            // Update content
            ChapterTitleTextBox.Text = chapter.Title;
            MainWritingTextBox.Text = chapter.Content;
            ChapterTitleTextBox.IsEnabled = true;
            MainWritingTextBox.IsEnabled = true;
            UpdateStatistics();
            
            // Fade in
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
            
            // Slide in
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

    private void ClearChapterEditor()
    {
        _currentChapter = null;
        _isUpdatingChapter = true;
        
        ChapterTitleTextBox.Clear();
        MainWritingTextBox.Clear();
        ChapterTitleTextBox.IsEnabled = false;
        MainWritingTextBox.IsEnabled = false;
        
        // Reset statistics
        WordCountChip.Content = "0 words";
        CharCountChip.Content = "0 chars";
        ReadingTimeChip.Content = "0 min read";
        
        // Show empty state
        EmptyStatePanel.Visibility = Visibility.Visible;
        
        _isUpdatingChapter = false;
    }

    private void UpdateStatistics()
    {
        if (string.IsNullOrWhiteSpace(MainWritingTextBox.Text))
        {
            WordCountChip.Content = "0 words";
            CharCountChip.Content = "0 chars";
            ReadingTimeChip.Content = "0 min read";
            return;
        }

        var text = MainWritingTextBox.Text.Trim();
        
        // Count words
        var words = text.Split(new[] { ' ', '\r', '\n', '\t' }, 
            StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;
        WordCountChip.Content = $"{wordCount:N0} word{(wordCount != 1 ? "s" : "")}";
        
        // Count characters (excluding whitespace)
        var charCount = text.Replace(" ", "").Replace("\r", "").Replace("\n", "").Replace("\t", "").Length;
        CharCountChip.Content = $"{charCount:N0} char{(charCount != 1 ? "s" : "")}";
        
        // Calculate reading time (average reading speed: 200 words per minute)
        var readingMinutes = Math.Ceiling(wordCount / 200.0);
        ReadingTimeChip.Content = $"{readingMinutes} min read";
    }

    private void UpdateStructureCount()
    {
        var volumeCount = _volumes.Count;
        var chapterCount = _volumes.Sum(v => v.Chapters.Count);
        
        StructureCountText.Text = $"{volumeCount} volume{(volumeCount != 1 ? "s" : "")} • {chapterCount} chapter{(chapterCount != 1 ? "s" : "")}";
    }

    private void UpdateEmptyState()
    {
        if (_volumes.Count == 0)
        {
            EmptyStatePanel.Visibility = Visibility.Visible;
        }
        else if (_currentChapter == null)
        {
            EmptyStatePanel.Visibility = Visibility.Visible;
        }
        else
        {
            EmptyStatePanel.Visibility = Visibility.Collapsed;
        }
    }

    #endregion

    #region Search Functionality

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = SearchTextBox.Text?.ToLower() ?? "";
        
        if (string.IsNullOrWhiteSpace(searchText))
        {
            // Show all items
            foreach (var volume in _volumes)
            {
                var volumeItem = FindTreeViewItem(StructureTreeView, volume);
                if (volumeItem != null)
                {
                    volumeItem.Visibility = Visibility.Visible;
                    
                    foreach (var chapter in volume.Chapters)
                    {
                        var chapterItem = FindTreeViewItem(volumeItem, chapter);
                        if (chapterItem != null)
                        {
                            chapterItem.Visibility = Visibility.Visible;
                        }
                    }
                }
            }
            return;
        }

        // Filter based on search
        foreach (var volume in _volumes)
        {
            var volumeItem = FindTreeViewItem(StructureTreeView, volume);
            if (volumeItem != null)
            {
                bool volumeMatches = volume.Title.ToLower().Contains(searchText);
                bool anyChapterMatches = false;

                foreach (var chapter in volume.Chapters)
                {
                    var chapterItem = FindTreeViewItem(volumeItem, chapter);
                    if (chapterItem != null)
                    {
                        bool chapterMatches = chapter.Title.ToLower().Contains(searchText);
                        chapterItem.Visibility = chapterMatches ? Visibility.Visible : Visibility.Collapsed;
                        
                        if (chapterMatches)
                        {
                            anyChapterMatches = true;
                        }
                    }
                }

                volumeItem.Visibility = (volumeMatches || anyChapterMatches) ? Visibility.Visible : Visibility.Collapsed;
                
                // Expand volumes that have matching chapters
                if (anyChapterMatches)
                {
                    volumeItem.IsExpanded = true;
                }
            }
        }
    }

    #endregion

    #region Focus Mode

    private void FocusMode_Toggled(object sender, RoutedEventArgs e)
    {
        _isFocusMode = FocusModeToggle.IsChecked == true;
        
        if (_isFocusMode)
        {
            // Hide toolbar and stats in focus mode
            var fadeOut = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(200)
            };
            
            ToolbarPanel.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            ToolbarPanel.IsHitTestVisible = false;
        }
        else
        {
            // Show toolbar and stats
            var fadeIn = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromMilliseconds(200)
            };
            
            ToolbarPanel.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            ToolbarPanel.IsHitTestVisible = true;
        }
    }

    #endregion

    #region Helper Methods

    private Volume? FindParentVolume(Chapter chapter)
    {
        foreach (var volume in _volumes)
        {
            if (volume.Chapters.Contains(chapter))
            {
                return volume;
            }
        }
        return null;
    }

    private void ExpandTreeViewItem(object item)
    {
        var treeViewItem = FindTreeViewItem(StructureTreeView, item);
        if (treeViewItem != null)
        {
            treeViewItem.IsExpanded = true;
        }
    }

    private void SelectTreeViewItem(object item)
    {
        var treeViewItem = FindTreeViewItem(StructureTreeView, item);
        if (treeViewItem != null)
        {
            treeViewItem.IsSelected = true;
        }
    }

    private TreeViewItem? FindTreeViewItem(ItemsControl container, object item)
    {
        if (container == null)
            return null;

        foreach (var child in container.Items)
        {
            var childContainer = container.ItemContainerGenerator.ContainerFromItem(child) as TreeViewItem;
            if (childContainer != null)
            {
                if (childContainer.Header == item || childContainer.DataContext == item)
                {
                    return childContainer;
                }

                var foundItem = FindTreeViewItem(childContainer, item);
                if (foundItem != null)
                {
                    return foundItem;
                }
            }
        }
        return null;
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}
