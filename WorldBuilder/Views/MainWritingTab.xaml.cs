using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Documents;
using System.Windows.Media;
using System.IO;
using System.Text;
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
    
    // Drag and Drop state
    private object? _draggedItem = null;
    private TreeViewItem? _draggedTreeViewItem = null;
    private TreeViewItem? _clickedTreeViewItem = null; // Track which item was actually clicked
    private Point _startPoint;
    private bool _isDragging = false;
    private bool _isDragOperation = false;
    private ScrollViewer? _sidebarScrollViewer = null;
    private System.Windows.Threading.DispatcherTimer? _autoScrollTimer = null;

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
        
        // Find the ScrollViewer in the sidebar
        _sidebarScrollViewer = FindParent<ScrollViewer>(StructureTreeView);
        
        // Initialize auto-scroll timer
        _autoScrollTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _autoScrollTimer.Tick += AutoScrollTimer_Tick;
        
        // Wire up navigation bar events
        NavigationBar.SetActiveTab(0); // Main Writing tab
        NavigationBar.NavigateToTab += (s, e) => NavigateToTab?.Invoke(s, e);
        NavigationBar.NavigateToDashboard += (s, e) => NavigateToDashboard?.Invoke(s, e);
        NavigationBar.ShowBookInfo += (s, e) => ShowBookInfo?.Invoke(s, e);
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
        if (sender is TreeViewItem item)
        {
            // Find the actual TreeViewItem that was clicked (could be a child)
            var originalSource = e.OriginalSource as DependencyObject;
            var clickedItem = (originalSource != null ? FindParent<TreeViewItem>(originalSource) : null) ?? item;
            
            // Store which item was actually clicked for drag operations
            _clickedTreeViewItem = clickedItem;
            _startPoint = e.GetPosition(null);

            // Prevent default TreeViewItem expansion behavior on mousedown for volumes
            // We'll handle expansion on mouseup instead
            if (item.DataContext is Volume && clickedItem == item)
            {
                // Check if the click is on a button - if so, don't prevent default
                if (originalSource != null)
                {
                    var button = FindParent<Button>(originalSource);
                    if (button == null)
                    {
                        // Prevent the default TreeViewItem expansion toggle
                        e.Handled = true;
                    }
                }
                else
                {
                    // Prevent the default TreeViewItem expansion toggle
                    e.Handled = true;
                }
            }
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
            _currentChapter.Content = GetRichTextContent();
            UpdateStatistics();
            OnDataChanged();
        }
    }

    private string GetRichTextContent()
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
            // If it's not XAML, treat it as plain text (for backwards compatibility)
            MainWritingTextBox.Document.Blocks.Clear();
            MainWritingTextBox.Document.Blocks.Add(new Paragraph(new Run(xamlContent)));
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
            SetRichTextContent(chapter.Content);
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
        MainWritingTextBox.Document.Blocks.Clear();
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
        TextRange textRange = new TextRange(
            MainWritingTextBox.Document.ContentStart,
            MainWritingTextBox.Document.ContentEnd);
        
        string text = textRange.Text.Trim();
        
        if (string.IsNullOrWhiteSpace(text))
        {
            WordCountChip.Text = "0 words";
            CharCountChip.Text = "0 chars";
            ReadingTimeChip.Text = "0 min read";
            return;
        }
        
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

    #region Sort Functionality

    private void SortButton_Click(object sender, RoutedEventArgs e)
    {
        var contextMenu = new ContextMenu();
        
        // Volume sort options
        var volumeHeader = new MenuItem { Header = "Sort Volumes", IsEnabled = false };
        contextMenu.Items.Add(volumeHeader);
        
        var sortVolumesByName = new MenuItem 
        { 
            Header = "Sort Volumes by Name (A-Z)"
        };
        sortVolumesByName.Click += (s, args) => SortVolumesByName();
        contextMenu.Items.Add(sortVolumesByName);
        
        var sortVolumesByNameDesc = new MenuItem 
        { 
            Header = "Sort Volumes by Name (Z-A)"
        };
        sortVolumesByNameDesc.Click += (s, args) => SortVolumesByNameDescending();
        contextMenu.Items.Add(sortVolumesByNameDesc);
        
        contextMenu.Items.Add(new Separator());
        
        // Chapter sort options
        var chapterHeader = new MenuItem { Header = "Sort Chapters", IsEnabled = false };
        contextMenu.Items.Add(chapterHeader);
        
        var sortChaptersByName = new MenuItem 
        { 
            Header = "Sort All Chapters by Name (A-Z)"
        };
        sortChaptersByName.Click += (s, args) => SortAllChaptersByName();
        contextMenu.Items.Add(sortChaptersByName);
        
        var sortChaptersByNameDesc = new MenuItem 
        { 
            Header = "Sort All Chapters by Name (Z-A)"
        };
        sortChaptersByNameDesc.Click += (s, args) => SortAllChaptersByNameDescending();
        contextMenu.Items.Add(sortChaptersByNameDesc);
        
        contextMenu.PlacementTarget = sender as Button;
        contextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        contextMenu.IsOpen = true;
    }

    private void SortVolumesByName()
    {
        var sortedVolumes = _volumes.OrderBy(v => v.Title, new NaturalStringComparer()).ToList();
        _volumes.Clear();
        foreach (var volume in sortedVolumes)
        {
            _volumes.Add(volume);
        }
        OnDataChanged();
    }

    private void SortVolumesByNameDescending()
    {
        var sortedVolumes = _volumes.OrderByDescending(v => v.Title, new NaturalStringComparer()).ToList();
        _volumes.Clear();
        foreach (var volume in sortedVolumes)
        {
            _volumes.Add(volume);
        }
        OnDataChanged();
    }

    private void SortAllChaptersByName()
    {
        foreach (var volume in _volumes)
        {
            var sortedChapters = volume.Chapters.OrderBy(c => c.Title, new NaturalStringComparer()).ToList();
            volume.Chapters.Clear();
            foreach (var chapter in sortedChapters)
            {
                volume.Chapters.Add(chapter);
            }
        }
        OnDataChanged();
    }

    private void SortAllChaptersByNameDescending()
    {
        foreach (var volume in _volumes)
        {
            var sortedChapters = volume.Chapters.OrderByDescending(c => c.Title, new NaturalStringComparer()).ToList();
            volume.Chapters.Clear();
            foreach (var chapter in sortedChapters)
            {
                volume.Chapters.Add(chapter);
            }
        }
        OnDataChanged();
    }

    /// <summary>
    /// Natural string comparer that sorts numbers numerically instead of alphabetically.
    /// For example: "Chapter 2" comes before "Chapter 10"
    /// </summary>
    private class NaturalStringComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            int xIndex = 0, yIndex = 0;

            while (xIndex < x.Length && yIndex < y.Length)
            {
                if (char.IsDigit(x[xIndex]) && char.IsDigit(y[yIndex]))
                {
                    // Both are digits, compare numerically
                    int xNum = ExtractNumber(x, ref xIndex);
                    int yNum = ExtractNumber(y, ref yIndex);

                    if (xNum != yNum)
                        return xNum.CompareTo(yNum);
                }
                else
                {
                    // Compare as characters (case-insensitive)
                    int result = char.ToLowerInvariant(x[xIndex]).CompareTo(char.ToLowerInvariant(y[yIndex]));
                    if (result != 0)
                        return result;

                    xIndex++;
                    yIndex++;
                }
            }

            return x.Length.CompareTo(y.Length);
        }

        private int ExtractNumber(string str, ref int index)
        {
            int number = 0;
            while (index < str.Length && char.IsDigit(str[index]))
            {
                number = number * 10 + (str[index] - '0');
                index++;
            }
            return number;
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

    #region Formatting Methods

    private void MainWritingTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // Handle Ctrl+B for Bold
        if (e.Key == System.Windows.Input.Key.B && 
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            Bold_Click(sender, e);
        }
        // Handle Ctrl+I for Italic
        else if (e.Key == System.Windows.Input.Key.I && 
                 (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            Italic_Click(sender, e);
        }
        // Handle Ctrl+U for Underline
        else if (e.Key == System.Windows.Input.Key.U && 
                 (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            Underline_Click(sender, e);
        }
    }

    private void Bold_Click(object sender, RoutedEventArgs e)
    {
        ToggleSelectionBold();
    }

    private void Italic_Click(object sender, RoutedEventArgs e)
    {
        ToggleSelectionItalic();
    }

    private void Underline_Click(object sender, RoutedEventArgs e)
    {
        ToggleSelectionUnderline();
    }

    private void ToggleSelectionBold()
    {
        if (_currentChapter == null) return;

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

    private void ToggleSelectionItalic()
    {
        if (_currentChapter == null) return;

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

    private void ToggleSelectionUnderline()
    {
        if (_currentChapter == null) return;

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

    #endregion

    #region Insert Methods

    private void InsertDivider_Click(object sender, RoutedEventArgs e)
    {
        InsertTextAtCursor("\n\n* * *\n\n");
    }

    private void InsertHorizontalLine_Click(object sender, RoutedEventArgs e)
    {
        InsertTextAtCursor("\n\n" + new string('-', 50) + "\n\n");
    }

    private void InsertTextAtCursor(string textToInsert)
    {
        if (_currentChapter == null) return;

        MainWritingTextBox.CaretPosition.InsertTextInRun(textToInsert);
        MainWritingTextBox.Focus();
    }

    #endregion

    #region Auto Format

    private void AutoFormat_Click(object sender, RoutedEventArgs e)
    {
        TextRange textRange = new TextRange(
            MainWritingTextBox.Document.ContentStart,
            MainWritingTextBox.Document.ContentEnd);
        
        if (_currentChapter == null || string.IsNullOrWhiteSpace(textRange.Text))
        {
            MessageBox.Show("No content to format.", "Auto Format", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new AutoFormatDialog
        {
            Owner = Window.GetWindow(this)
        };
        
        if (dialog.ShowDialog() == true)
        {
            string originalText = textRange.Text;
            string formattedText = AutoFormatText(originalText, dialog);
            
            // Clear and rebuild document with formatted text
            MainWritingTextBox.Document.Blocks.Clear();
            
            var paragraphs = formattedText.Split(new[] { "\n\n" }, StringSplitOptions.None);
            foreach (var para in paragraphs)
            {
                if (!string.IsNullOrWhiteSpace(para))
                {
                    MainWritingTextBox.Document.Blocks.Add(new Paragraph(new Run(para)));
                }
            }
            
            UpdateStatus("Document auto-formatted successfully");
            MessageBox.Show("Chapter formatted successfully!", "Auto Format", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private string AutoFormatText(string text, AutoFormatDialog options)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        // Split into paragraphs
        var paragraphs = text.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.None);
        var formattedParagraphs = new List<string>();

        foreach (var paragraph in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(paragraph))
            {
                // If not removing extra lines, keep empty paragraphs
                if (!options.RemoveExtraLines)
                {
                    formattedParagraphs.Add("");
                }
                continue;
            }

            var lines = paragraph.Split(new[] { "\r\n", "\n" }, 
                options.RemoveExtraLines ? StringSplitOptions.RemoveEmptyEntries : StringSplitOptions.None);
            var trimmedLines = new List<string>();

            foreach (var line in lines)
            {
                string trimmedLine = line.Trim();
                
                if (string.IsNullOrWhiteSpace(trimmedLine))
                {
                    if (!options.RemoveExtraLines)
                    {
                        trimmedLines.Add("");
                    }
                    continue;
                }

                // Check if it's a scene divider
                bool isSceneDivider = trimmedLine.StartsWith("***") || 
                                     trimmedLine.StartsWith("* * *") || 
                                     trimmedLine.All(c => c == '-' || c == '*' || char.IsWhiteSpace(c));
                
                if (isSceneDivider && options.PreserveSceneBreaks)
                {
                    trimmedLines.Add(trimmedLine);
                    continue;
                }

                // Check if it's dialogue (starts with quote)
                bool isDialogue = trimmedLine.StartsWith("\"") || 
                                 trimmedLine.StartsWith("\u201C") || 
                                 trimmedLine.StartsWith("'");
                
                if (isDialogue && options.FormatDialogue && options.IndentParagraphs)
                {
                    // Dialogue: indent with tab
                    trimmedLines.Add("\t" + trimmedLine);
                }
                else if (options.IndentParagraphs && !isSceneDivider)
                {
                    // Regular paragraph: indent with tab
                    trimmedLines.Add("\t" + trimmedLine);
                }
                else
                {
                    // No indentation
                    trimmedLines.Add(trimmedLine);
                }
            }

            if (trimmedLines.Count > 0)
            {
                formattedParagraphs.Add(string.Join("\n", trimmedLines));
            }
        }

        // Join paragraphs with double line breaks
        return string.Join("\n\n", formattedParagraphs);
    }

    #endregion

    #region Font Customization

    private void FontFamily_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (MainWritingTextBox == null || FontFamilyComboBox.SelectedItem == null)
            return;

        var selectedFont = ((ComboBoxItem)FontFamilyComboBox.SelectedItem).Content.ToString();
        if (selectedFont != null)
        {
            MainWritingTextBox.FontFamily = new FontFamily(selectedFont);
        }
    }

    private void FontSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (MainWritingTextBox == null || FontSizeComboBox.SelectedItem == null)
            return;

        var selectedSize = ((ComboBoxItem)FontSizeComboBox.SelectedItem).Content.ToString();
        if (selectedSize != null && int.TryParse(selectedSize, out int fontSize))
        {
            MainWritingTextBox.FontSize = fontSize;
        }
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    #region Drag and Drop

    private void TreeViewItem_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
        {
            _isDragging = false;
            return;
        }

        if (!_isDragging && _clickedTreeViewItem != null)
        {
            _isDragging = true;
        }

        if (_isDragging && _draggedItem == null && !_isDragOperation && _clickedTreeViewItem != null)
        {
            var currentPosition = e.GetPosition(null);
            var diff = _startPoint - currentPosition;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                // Use the clicked item, not the sender (which could be a parent)
                var treeViewItem = _clickedTreeViewItem;
                _draggedItem = treeViewItem.DataContext;
                _draggedTreeViewItem = treeViewItem;
                _isDragOperation = true;
                
                // Add visual feedback to dragged item
                var border = treeViewItem.Template?.FindName("Bd", treeViewItem) as Border;
                if (border != null)
                {
                    var opacityAnim = new DoubleAnimation(0.5, TimeSpan.FromMilliseconds(200));
                    border.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
                }
                
                DragDrop.DoDragDrop(treeViewItem, _draggedItem, DragDropEffects.Move);
                
                // Reset visual feedback
                if (border != null)
                {
                    var opacityAnim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(200));
                    border.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
                }
                
                // Reset state
                _draggedItem = null;
                _draggedTreeViewItem = null;
                _clickedTreeViewItem = null;
                _isDragging = false;
                _isDragOperation = false;
                
                // Clear all drop indicators
                ClearAllDropIndicators();
            }
        }
    }

    private void TreeViewItem_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (sender is not TreeViewItem targetItem)
            return;

        var targetDataContext = targetItem.DataContext;
        if (targetDataContext == null || _draggedItem == null)
            return;

        // Don't allow dropping on itself
        if (targetDataContext == _draggedItem)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        // Check if we need to auto-scroll
        CheckAutoScroll(e);

        // Determine drop position
        var position = e.GetPosition(targetItem);
        var dropPosition = GetDropPosition(targetItem, position);
        
        // Show appropriate drop indicator
        ShowDropIndicator(targetItem, dropPosition);

        // Set cursor
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void TreeViewItem_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (sender is not TreeViewItem targetItem || _draggedItem == null)
            return;

        var targetDataContext = targetItem.DataContext;
        if (targetDataContext == null)
            return;

        try
        {
            // Clear all drop indicators
            ClearAllDropIndicators();
            
            // Stop auto-scrolling
            if (_autoScrollTimer != null)
            {
                _autoScrollTimer.Stop();
            }

            // Handle different drop scenarios
            if (_draggedItem is Volume draggedVolume && targetDataContext is Volume targetVolume)
            {
                // Moving volume to new position - use actual drop position
                var dropPosition = GetDropPosition(targetItem, e.GetPosition(targetItem));
                HandleVolumeReorder(draggedVolume, targetVolume, targetItem, e, dropPosition);
            }
            else if (_draggedItem is Chapter draggedChapter && targetDataContext is Chapter targetChapter)
            {
                // Moving chapter to new position
                HandleChapterReorder(draggedChapter, targetChapter, targetItem, e);
            }
            else if (_draggedItem is Chapter draggedChapter2 && targetDataContext is Volume targetVolume2)
            {
                // Moving chapter to different volume
                HandleChapterToVolume(draggedChapter2, targetVolume2, targetItem, e);
            }

            OnDataChanged();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during drag and drop: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            MessageBox.Show($"Error during drag and drop: {ex.Message}", "Error", 
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _draggedItem = null;
            _draggedTreeViewItem = null;
            _clickedTreeViewItem = null;
            _isDragging = false;
            _isDragOperation = false;
        }
    }

    private void TreeViewItem_DragLeave(object sender, System.Windows.DragEventArgs e)
    {
        if (sender is TreeViewItem item)
        {
            HideDropIndicator(item);
        }
        
        // Stop auto-scrolling when leaving the item
        if (_autoScrollTimer != null)
        {
            _autoScrollTimer.Stop();
        }
    }
    
    private void TreeViewItem_PreviewMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is TreeViewItem item && _clickedTreeViewItem != null && !_isDragOperation)
        {
            // Find the actual TreeViewItem that was clicked (could be a child)
            var originalSource = e.OriginalSource as DependencyObject;
            var clickedItem = (originalSource != null ? FindParent<TreeViewItem>(originalSource) : null) ?? item;
            
            // Only handle volume expansion if we clicked directly on the volume (not a child chapter)
            if (item.DataContext is Volume && clickedItem == item)
            {
                // Check if the click is on a button
                if (originalSource != null)
                {
                    var button = FindParent<Button>(originalSource);
                    if (button != null)
                    {
                        // Reset clicked item when mouse button is released
                        _clickedTreeViewItem = null;
                        _isDragging = false;
                        return; // Let the button handle the click
                    }
                }
                
                // Toggle expansion on mouse up for volumes
                item.IsExpanded = !item.IsExpanded;
                item.IsSelected = true;
                e.Handled = true;
            }
            
            // Reset clicked item when mouse button is released
            _clickedTreeViewItem = null;
            _isDragging = false;
        }
    }

    private void TreeViewItem_GiveFeedback(object sender, System.Windows.GiveFeedbackEventArgs e)
    {
        // Set cursor based on effect
        if (e.Effects.HasFlag(DragDropEffects.Move))
        {
            e.UseDefaultCursors = false;
            System.Windows.Input.Mouse.SetCursor(System.Windows.Input.Cursors.Hand);
        }
        else
        {
            e.UseDefaultCursors = true;
        }
        e.Handled = true;
    }

    private enum DropPosition
    {
        Top,
        Bottom,
        Inside
    }

    private DropPosition GetDropPosition(TreeViewItem item, Point position)
    {
        var itemHeight = item.ActualHeight;
        var relativeY = position.Y;

        // Determine if we're in the top or bottom half
        if (relativeY < itemHeight / 2)
            return DropPosition.Top;
        else
            return DropPosition.Bottom;
    }

    private void ShowDropIndicator(TreeViewItem item, DropPosition position)
    {
        HideDropIndicator(item);

        var template = item.Template;
        if (template == null) return;

        if (position == DropPosition.Top)
        {
            var topIndicator = template.FindName("TopDropIndicator", item) as Border;
            if (topIndicator != null)
            {
                topIndicator.Visibility = Visibility.Visible;
                topIndicator.Opacity = 1.0;
            }
        }
        else if (position == DropPosition.Bottom)
        {
            var bottomIndicator = template.FindName("BottomDropIndicator", item) as Border;
            if (bottomIndicator != null)
            {
                bottomIndicator.Visibility = Visibility.Visible;
                bottomIndicator.Opacity = 1.0;
            }
        }
    }

    private void HideDropIndicator(TreeViewItem item)
    {
        var template = item.Template;
        if (template == null) return;

        var topIndicator = template.FindName("TopDropIndicator", item) as Border;
        var bottomIndicator = template.FindName("BottomDropIndicator", item) as Border;

        if (topIndicator != null)
        {
            topIndicator.Visibility = Visibility.Collapsed;
            topIndicator.Opacity = 0;
        }

        if (bottomIndicator != null)
        {
            bottomIndicator.Visibility = Visibility.Collapsed;
            bottomIndicator.Opacity = 0;
        }
    }

    private void ClearAllDropIndicators()
    {
        foreach (var volume in _volumes)
        {
            var volumeItem = FindTreeViewItem(StructureTreeView, volume);
            if (volumeItem != null)
            {
                HideDropIndicator(volumeItem);

                foreach (var chapter in volume.Chapters)
                {
                    var chapterItem = FindTreeViewItem(volumeItem, chapter);
                    if (chapterItem != null)
                    {
                        HideDropIndicator(chapterItem);
                    }
                }
            }
        }
    }

    private void HandleVolumeReorder(Volume draggedVolume, Volume targetVolume, TreeViewItem targetItem, System.Windows.DragEventArgs e, DropPosition position)
    {
        var draggedIndex = _volumes.IndexOf(draggedVolume);
        var targetIndex = _volumes.IndexOf(targetVolume);

        if (draggedIndex == targetIndex) return;

        // Remove from old position
        _volumes.RemoveAt(draggedIndex);

        // Adjust target index if needed
        if (draggedIndex < targetIndex)
        {
            targetIndex--;
        }

        // Insert at new position
        if (position == DropPosition.Bottom)
        {
            targetIndex++;
        }

        _volumes.Insert(targetIndex, draggedVolume);
    }

    private void HandleChapterReorder(Chapter draggedChapter, Chapter targetChapter, TreeViewItem targetItem, System.Windows.DragEventArgs e)
    {
        var parentVolume = FindParentVolume(draggedChapter);
        var targetParentVolume = FindParentVolume(targetChapter);

        if (parentVolume == null || targetParentVolume == null) return;
        
        // If different volumes, this should be handled by HandleChapterToVolume
        if (parentVolume != targetParentVolume) 
        {
            HandleChapterToVolume(draggedChapter, targetParentVolume, targetItem, e);
            return;
        }

        var draggedIndex = parentVolume.Chapters.IndexOf(draggedChapter);
        var targetIndex = parentVolume.Chapters.IndexOf(targetChapter);

        if (draggedIndex == targetIndex) return;

        var position = GetDropPosition(targetItem, e.GetPosition(targetItem));

        // Remove from old position
        parentVolume.Chapters.RemoveAt(draggedIndex);

        // Adjust target index if needed
        if (draggedIndex < targetIndex)
        {
            targetIndex--;
        }

        // Insert at new position
        if (position == DropPosition.Bottom)
        {
            targetIndex++;
        }

        parentVolume.Chapters.Insert(targetIndex, draggedChapter);
    }

    private void HandleChapterToVolume(Chapter draggedChapter, Volume targetVolume, TreeViewItem targetItem, System.Windows.DragEventArgs e)
    {
        var sourceVolume = FindParentVolume(draggedChapter);
        if (sourceVolume == null) return;

        // Don't move if it's the same volume
        if (sourceVolume == targetVolume) return;

        // Remove from source volume
        sourceVolume.Chapters.Remove(draggedChapter);

        // Determine where to insert in the target volume
        var position = GetDropPosition(targetItem, e.GetPosition(targetItem));
        
        // Check if we're dropping on a specific chapter in the target volume
        if (targetItem.DataContext is Chapter targetChapter)
        {
            var targetChapterIndex = targetVolume.Chapters.IndexOf(targetChapter);
            
            if (targetChapterIndex >= 0)
            {
                // Insert at the position of the target chapter
                if (position == DropPosition.Bottom)
                {
                    targetVolume.Chapters.Insert(targetChapterIndex + 1, draggedChapter);
                }
                else
                {
                    targetVolume.Chapters.Insert(targetChapterIndex, draggedChapter);
                }
            }
            else
            {
                // Fallback: add to end
                targetVolume.Chapters.Add(draggedChapter);
            }
        }
        else
        {
            // Dropping on the volume itself, add to the end
            targetVolume.Chapters.Add(draggedChapter);
        }

        // Expand target volume to show the moved chapter
        ExpandTreeViewItem(targetVolume);
    }

    private void CheckAutoScroll(System.Windows.DragEventArgs e)
    {
        if (_sidebarScrollViewer == null || _autoScrollTimer == null)
            return;

        var scrollViewerBounds = new Rect(0, 0, _sidebarScrollViewer.ActualWidth, _sidebarScrollViewer.ActualHeight);
        var mousePos = e.GetPosition(_sidebarScrollViewer);
        
        const double scrollZone = 30; // Distance from edge to trigger auto-scroll

        bool shouldScroll = false;

        // Check if mouse is near top edge
        if (mousePos.Y < scrollZone && _sidebarScrollViewer.VerticalOffset > 0)
        {
            shouldScroll = true;
        }
        // Check if mouse is near bottom edge
        else if (mousePos.Y > scrollViewerBounds.Height - scrollZone && 
                 _sidebarScrollViewer.VerticalOffset < _sidebarScrollViewer.ScrollableHeight)
        {
            shouldScroll = true;
        }

        if (shouldScroll)
        {
            if (!_autoScrollTimer.IsEnabled)
            {
                _autoScrollTimer.Start();
            }
        }
        else
        {
            _autoScrollTimer.Stop();
        }
    }

    private void AutoScrollTimer_Tick(object? sender, EventArgs e)
    {
        if (_sidebarScrollViewer == null)
            return;

        var mousePos = System.Windows.Input.Mouse.GetPosition(_sidebarScrollViewer);
        const double scrollSpeed = 5;

        // Scroll up if near top
        if (mousePos.Y < 30 && _sidebarScrollViewer.VerticalOffset > 0)
        {
            _sidebarScrollViewer.ScrollToVerticalOffset(_sidebarScrollViewer.VerticalOffset - scrollSpeed);
        }
        // Scroll down if near bottom
        else if (mousePos.Y > _sidebarScrollViewer.ActualHeight - 30 && 
                 _sidebarScrollViewer.VerticalOffset < _sidebarScrollViewer.ScrollableHeight)
        {
            _sidebarScrollViewer.ScrollToVerticalOffset(_sidebarScrollViewer.VerticalOffset + scrollSpeed);
        }
    }

    #endregion
}
