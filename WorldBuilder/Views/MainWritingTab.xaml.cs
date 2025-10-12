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
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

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
        Volume? volume = null;
        
        // Try to get volume from context menu or selected item
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume vol)
        {
            volume = vol;
        }
        else
        {
            volume = StructureTreeView.SelectedItem as Volume;
        }
        
        if (volume != null)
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
        Chapter? chapter = null;
        
        // Try to get chapter from context menu or selected item
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chap)
        {
            chapter = chap;
        }
        else
        {
            chapter = StructureTreeView.SelectedItem as Chapter;
        }

        if (chapter != null)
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

    // Forward mouse wheel events to parent ScrollViewer
    private void StructureTreeView_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (sender is TreeView treeView)
        {
            // Find the parent ScrollViewer
            var scrollViewer = FindParent<ScrollViewer>(treeView);
            if (scrollViewer != null)
            {
                // Forward the scroll event to the ScrollViewer
                if (e.Delta > 0)
                {
                    scrollViewer.LineUp();
                }
                else
                {
                    scrollViewer.LineDown();
                }
                
                e.Handled = true;
            }
        }
    }
    
    // Single-click expand handler
    private void TreeViewItem_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is TreeViewItem item && item.DataContext is Volume)
        {
            // Check if the click is on a button or a child TreeViewItem
            var originalSource = e.OriginalSource as DependencyObject;
            
            // Don't handle if clicking on a button
            if (originalSource != null)
            {
                var button = FindParent<Button>(originalSource);
                if (button != null)
                {
                    return; // Let the button handle the click
                }
                
                // Don't handle if clicking on a child TreeViewItem (chapter)
                var clickedTreeViewItem = FindParent<TreeViewItem>(originalSource);
                if (clickedTreeViewItem != null && clickedTreeViewItem != item)
                {
                    return; // This is a click on a child item
                }
            }
            
            // Toggle expansion on single click for volumes
            item.IsExpanded = !item.IsExpanded;
            item.IsSelected = true;
            e.Handled = true;
        }
    }
    
    // Helper method to find parent of specific type
    private T? FindParent<T>(DependencyObject child) where T : DependencyObject
    {
        DependencyObject parentObject = child;
        
        while (parentObject != null)
        {
            if (parentObject is T parent)
            {
                return parent;
            }
            
            parentObject = System.Windows.Media.VisualTreeHelper.GetParent(parentObject);
        }
        
        return null;
    }

    // Quick add chapter button (shown on hover)
    private void QuickAddChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Volume volume)
        {
            var newChapter = new Chapter { Title = $"Chapter {volume.Chapters.Count + 1}" };
            volume.Chapters.Add(newChapter);
            
            // Expand the volume and select the new chapter
            ExpandTreeViewItem(volume);
            SelectTreeViewItem(newChapter);
            UpdateEmptyState();
            UpdateStructureCount();
            OnDataChanged();
        }
    }

    // Context menu: Add chapter to specific volume
    private void AddChapterToVolume_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume volume)
        {
            var newChapter = new Chapter { Title = $"Chapter {volume.Chapters.Count + 1}" };
            volume.Chapters.Add(newChapter);
            
            // Expand the volume and select the new chapter
            ExpandTreeViewItem(volume);
            SelectTreeViewItem(newChapter);
            UpdateEmptyState();
            UpdateStructureCount();
            OnDataChanged();
        }
    }

    // Context menu: Rename volume
    private void RenameVolume_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume volume)
        {
            var dialog = new TextInputDialog("Rename Volume", "Volume Title:", volume.Title)
            {
                Owner = Window.GetWindow(this)
            };
            
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                volume.Title = dialog.InputText;
                OnDataChanged();
            }
        }
    }

    // Context menu: Rename chapter
    private void RenameChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chapter)
        {
            var dialog = new TextInputDialog("Rename Chapter", "Chapter Title:", chapter.Title)
            {
                Owner = Window.GetWindow(this)
            };
            
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                chapter.Title = dialog.InputText;
                if (_currentChapter == chapter)
                {
                    _isUpdatingChapter = true;
                    ChapterTitleTextBox.Text = chapter.Title;
                    _isUpdatingChapter = false;
                }
                OnDataChanged();
            }
        }
    }

    // Context menu: Duplicate chapter
    private void DuplicateChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chapter)
        {
            var parentVolume = FindParentVolume(chapter);
            if (parentVolume != null)
            {
                var duplicatedChapter = new Chapter
                {
                    Title = $"{chapter.Title} (Copy)",
                    Content = chapter.Content
                };
                
                var index = parentVolume.Chapters.IndexOf(chapter);
                parentVolume.Chapters.Insert(index + 1, duplicatedChapter);
                
                SelectTreeViewItem(duplicatedChapter);
                OnDataChanged();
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
            var newTitle = ChapterTitleTextBox.Text;
            
            // Validate title - don't allow empty titles
            if (string.IsNullOrWhiteSpace(newTitle))
            {
                // Don't update if title is empty
                return;
            }
            
            // Update title if it's different
            if (_currentChapter.Title != newTitle)
            {
                _currentChapter.Title = newTitle;
                OnDataChanged();
            }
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

        // Hide empty state and show chapter header
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        ChapterHeaderPanel.Visibility = Visibility.Visible;
        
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
        
        // Hide chapter header
        ChapterHeaderPanel.Visibility = Visibility.Collapsed;
        
        // Reset statistics
        WordCountChip.Text = "0 words";
        CharCountChip.Text = "0 chars";
        ReadingTimeChip.Text = "0 min read";
        
        // Show empty state
        EmptyStatePanel.Visibility = Visibility.Visible;
        
        _isUpdatingChapter = false;
    }

    private void UpdateStatistics()
    {
        if (string.IsNullOrWhiteSpace(MainWritingTextBox.Text))
        {
            WordCountChip.Text = "0 words";
            CharCountChip.Text = "0 chars";
            ReadingTimeChip.Text = "0 min read";
            return;
        }

        var text = MainWritingTextBox.Text.Trim();
        
        // Count words
        var words = text.Split(new[] { ' ', '\r', '\n', '\t' }, 
            StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;
        WordCountChip.Text = $"{wordCount:N0} word{(wordCount != 1 ? "s" : "")}";
        
        // Count characters (excluding whitespace)
        var charCount = text.Replace(" ", "").Replace("\r", "").Replace("\n", "").Replace("\t", "").Length;
        CharCountChip.Text = $"{charCount:N0} char{(charCount != 1 ? "s" : "")}";
        
        // Calculate reading time (average reading speed: 200 words per minute)
        var readingMinutes = Math.Ceiling(wordCount / 200.0);
        ReadingTimeChip.Text = $"{readingMinutes} min read";
    }

    private void UpdateStructureCount()
    {
        var volumeCount = _volumes.Count;
        var chapterCount = _volumes.Sum(v => v.Chapters.Count);
        
        StructureCountText.Text = $"{volumeCount} volume{(volumeCount != 1 ? "s" : "")} • {chapterCount} chapter{(chapterCount != 1 ? "s" : "")}";
    }

    private void UpdateEmptyState()
    {
        var hasVolumes = _volumes.Count > 0;
        var hasChapters = _volumes.Any(v => v.Chapters.Count > 0);
        
        if (_currentChapter == null)
        {
            EmptyStatePanel.Visibility = Visibility.Visible;
            ChapterHeaderPanel.Visibility = Visibility.Collapsed;
            
            // Update message based on book content
            if (!hasVolumes)
            {
                // No volumes at all
                EmptyStateTitle.Text = "Ready to write your story?";
                EmptyStateMessage.Text = "Right-click in the sidebar to create volumes and chapters";
                EmptyStateActions.Visibility = Visibility.Visible;
            }
            else if (!hasChapters)
            {
                // Has volumes but no chapters
                EmptyStateTitle.Text = "Create your first chapter";
                EmptyStateMessage.Text = "Right-click on a volume in the sidebar to add chapters";
                EmptyStateActions.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Has content but no chapter selected
                EmptyStateTitle.Text = "Select a chapter to start writing";
                EmptyStateMessage.Text = "Choose a chapter from the sidebar to begin or continue writing";
                EmptyStateActions.Visibility = Visibility.Collapsed;
            }
        }
        else
        {
            EmptyStatePanel.Visibility = Visibility.Collapsed;
            ChapterHeaderPanel.Visibility = Visibility.Visible;
        }
    }

    #endregion

    #region Search Functionality

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = SearchTextBox.Text?.ToLower() ?? "";
        
        // Show/hide clear button
        ClearSearchButton.Visibility = string.IsNullOrWhiteSpace(searchText) 
            ? Visibility.Collapsed 
            : Visibility.Visible;
        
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

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Clear();
        SearchTextBox.Focus();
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

    #region Navigation Handlers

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

    #endregion

    #region Status Bar Methods

    public void UpdateStatus(string message)
    {
        StatusTextBlock.Text = message;
    }

    public void UpdateAutoSaveStatus(bool isEnabled)
    {
        AutoSaveStatusTextBlock.Text = $"Autosave: {(isEnabled ? "On" : "Off")}";
    }

    public void UpdateLastSaved(DateTime lastSaved)
    {
        LastSavedTextBlock.Text = $"Last saved: {lastSaved:HH:mm:ss}";
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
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
