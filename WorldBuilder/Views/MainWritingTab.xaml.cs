using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

public partial class MainWritingTab : UserControl
{
    private readonly ObservableCollection<Volume> _volumes = new();
    private Chapter? _currentChapter = null;
    private bool _isUpdatingChapter = false;

    public event EventHandler? DataChanged;
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public MainWritingTab()
    {
        InitializeComponent();
        StructureTreeViewControl.LoadVolumes(_volumes);
        UpdateEmptyState();
        UpdateStructureCount();
        
        NavigationBar.SetActiveTab(0);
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

    #region Volume and Chapter Management

    private void AddVolume_Click(object sender, RoutedEventArgs e)
    {
        var newVolume = new Volume { Title = $"Volume {_volumes.Count + 1}" };
        _volumes.Add(newVolume);
        
        StructureTreeViewControl.ExpandVolume(newVolume);
        UpdateEmptyState();
        UpdateStructureCount();
        OnDataChanged();
    }

    private void StructureTreeView_VolumeSelected(object? sender, Volume volume)
    {
        // Volume selected - clear editor
        ClearChapterEditor();
    }

    private void StructureTreeView_ChapterSelected(object? sender, Chapter chapter)
    {
        LoadChapterWithAnimation(chapter);
    }

    private void StructureTreeView_VolumeDeleted(object? sender, Volume volume)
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

    private void StructureTreeView_ChapterDeleted(object? sender, Chapter chapter)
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

    private void StructureTreeView_VolumeRenamed(object? sender, Volume volume)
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

    private void StructureTreeView_ChapterRenamed(object? sender, Chapter chapter)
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
                UpdateEmptyState();
                _isUpdatingChapter = false;
            }
            OnDataChanged();
        }
    }

    #endregion

    #region Chapter Editor

    private void LoadChapterWithAnimation(Chapter chapter)
    {
        _currentChapter = chapter;
        ChapterEditorControl.LoadChapter(chapter);
        UpdateEmptyState();
        UpdateStatistics();
    }

    private void ClearChapterEditor()
    {
        _currentChapter = null;
        ChapterEditorControl.ClearEditor();
        UpdateEmptyState();
        UpdateStatistics();
    }

    private void ChapterEditor_ChapterTitleChanged(object? sender, string newTitle)
    {
        if (!_isUpdatingChapter)
        {
            OnDataChanged();
        }
    }

    private void ChapterEditor_ChapterContentChanged(object? sender, string content)
    {
        if (!_isUpdatingChapter)
        {
            UpdateStatistics();
            OnDataChanged();
        }
    }

    private void ChapterEditor_FocusModeToggled(object? sender, bool isFocusMode)
    {
        // Handle focus mode if needed
    }

    #endregion

    #region Writing Toolbar

    private void WritingToolbar_BoldClicked(object? sender, EventArgs e)
    {
        ChapterEditorControl.ToggleBold();
    }

    private void WritingToolbar_ItalicClicked(object? sender, EventArgs e)
    {
        ChapterEditorControl.ToggleItalic();
    }

    private void WritingToolbar_UnderlineClicked(object? sender, EventArgs e)
    {
        ChapterEditorControl.ToggleUnderline();
    }

    private void WritingToolbar_InsertDividerClicked(object? sender, EventArgs e)
    {
        ChapterEditorControl.InsertTextAtCursor("\n\n* * *\n\n");
    }

    private void WritingToolbar_InsertHorizontalLineClicked(object? sender, EventArgs e)
    {
        ChapterEditorControl.InsertTextAtCursor("\n\n" + new string('-', 50) + "\n\n");
    }

    private void WritingToolbar_AutoFormatClicked(object? sender, EventArgs e)
    {
        // Auto format functionality can be implemented here
        MessageBox.Show("Auto format feature coming soon!", "Auto Format", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void WritingToolbar_FontFamilyChanged(object? sender, FontFamily fontFamily)
    {
        ChapterEditorControl.SetFontFamily(fontFamily);
    }

    private void WritingToolbar_FontSizeChanged(object? sender, int fontSize)
    {
        ChapterEditorControl.SetFontSize(fontSize);
    }

    #endregion

    #region Search and Sort

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = SearchTextBox.Text?.ToLower() ?? "";
        
        ClearSearchButton.Visibility = string.IsNullOrWhiteSpace(searchText) 
            ? Visibility.Collapsed 
            : Visibility.Visible;
        
        // Search functionality can be implemented here
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Clear();
        SearchTextBox.Focus();
    }

    private void SortButton_Click(object sender, RoutedEventArgs e)
    {
        var contextMenu = new ContextMenu();
        
        var volumeHeader = new MenuItem { Header = "Sort Volumes", IsEnabled = false };
        contextMenu.Items.Add(volumeHeader);
        
        var sortVolumesByName = new MenuItem { Header = "Sort Volumes by Name (A-Z)" };
        sortVolumesByName.Click += (s, args) => SortVolumesByName();
        contextMenu.Items.Add(sortVolumesByName);
        
        var sortVolumesByNameDesc = new MenuItem { Header = "Sort Volumes by Name (Z-A)" };
        sortVolumesByNameDesc.Click += (s, args) => SortVolumesByNameDescending();
        contextMenu.Items.Add(sortVolumesByNameDesc);
        
        contextMenu.Items.Add(new Separator());
        
        var chapterHeader = new MenuItem { Header = "Sort Chapters", IsEnabled = false };
        contextMenu.Items.Add(chapterHeader);
        
        var sortChaptersByName = new MenuItem { Header = "Sort All Chapters by Name (A-Z)" };
        sortChaptersByName.Click += (s, args) => SortAllChaptersByName();
        contextMenu.Items.Add(sortChaptersByName);
        
        var sortChaptersByNameDesc = new MenuItem { Header = "Sort All Chapters by Name (Z-A)" };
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

    private void UpdateStatistics()
    {
        var statsPanel = ChapterEditorControl.GetStatisticsPanel();
        
        if (_currentChapter == null)
        {
            statsPanel.UpdateStatistics(0, 0, 0);
            return;
        }

        // Use the chapter's content directly
        var content = _currentChapter.Content;
        
        if (string.IsNullOrWhiteSpace(content))
        {
            statsPanel.UpdateStatistics(0, 0, 0);
            return;
        }
        
        // Try to extract plain text from XAML content
        string text;
        try
        {
            var flowDoc = new System.Windows.Documents.FlowDocument();
            var range = new System.Windows.Documents.TextRange(flowDoc.ContentStart, flowDoc.ContentEnd);
            using (var ms = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)))
            {
                range.Load(ms, System.Windows.DataFormats.Xaml);
            }
            text = new System.Windows.Documents.TextRange(flowDoc.ContentStart, flowDoc.ContentEnd).Text;
        }
        catch
        {
            // If XAML parsing fails, use the content as-is
            text = content;
        }
        
        if (string.IsNullOrWhiteSpace(text))
        {
            statsPanel.UpdateStatistics(0, 0, 0);
            return;
        }
        
        var words = text.Split(new[] { ' ', '\r', '\n', '\t' }, 
            StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;
        
        var charCount = text.Replace(" ", "").Replace("\r", "").Replace("\n", "").Replace("\t", "").Length;
        
        var readingMinutes = Math.Ceiling(wordCount / 200.0);
        
        statsPanel.UpdateStatistics(wordCount, charCount, readingMinutes);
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
        
        ChapterEditorControl.UpdateEmptyState(hasVolumes, hasChapters);
    }

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Natural String Comparer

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
                    int xNum = ExtractNumber(x, ref xIndex);
                    int yNum = ExtractNumber(y, ref yIndex);

                    if (xNum != yNum)
                        return xNum.CompareTo(yNum);
                }
                else
                {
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

    #region Status Bar Methods

    public void UpdateStatus(string message)
    {
        // Status updates can be implemented here
    }

    public void UpdateAutoSaveStatus(bool isEnabled)
    {
        var statsPanel = ChapterEditorControl.GetStatisticsPanel();
        statsPanel.UpdateAutoSaveStatus(isEnabled);
    }

    public void UpdateLastSaved(DateTime lastSaved)
    {
        var statsPanel = ChapterEditorControl.GetStatisticsPanel();
        statsPanel.UpdateLastSaved(lastSaved);
    }

    #endregion
}



