using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

public partial class StructureTreeView : UserControl
{
    private ObservableCollection<Volume>? _volumes;
    private object? _draggedItem = null;
    private TreeViewItem? _draggedTreeViewItem = null;
    private TreeViewItem? _clickedTreeViewItem = null;
    private Point _startPoint;
    private bool _isDragging = false;
    private bool _isDragOperation = false;

    public event EventHandler<Volume>? VolumeSelected;
    public event EventHandler<Chapter>? ChapterSelected;
    public event EventHandler<Chapter>? ChapterAdded;
    public event EventHandler<Volume>? VolumeDeleted;
    public event EventHandler<Chapter>? ChapterDeleted;
    public event EventHandler<Volume>? VolumeRenamed;
    public event EventHandler<Chapter>? ChapterRenamed;
    public event EventHandler<Chapter>? ChapterDuplicated;

    public StructureTreeView()
    {
        InitializeComponent();
        TreeViewControl.SelectedItemChanged += StructureTreeView_SelectedItemChanged;
    }

    public void LoadVolumes(ObservableCollection<Volume> volumes)
    {
        _volumes = volumes;
        TreeViewControl.ItemsSource = _volumes;
    }

    private void TreeViewControl_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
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

    public void ExpandVolume(Volume volume)
    {
        var treeViewItem = FindTreeViewItem(TreeViewControl, volume);
        if (treeViewItem != null)
        {
            treeViewItem.IsExpanded = true;
        }
    }

    public void SelectChapter(Chapter chapter)
    {
        var treeViewItem = FindTreeViewItem(TreeViewControl, chapter);
        if (treeViewItem != null)
        {
            treeViewItem.IsSelected = true;
        }
    }

    private void StructureTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is Volume volume)
        {
            VolumeSelected?.Invoke(this, volume);
        }
        else if (e.NewValue is Chapter chapter)
        {
            ChapterSelected?.Invoke(this, chapter);
        }
    }

    private void TreeViewItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is TreeViewItem item)
        {
            var originalSource = e.OriginalSource as DependencyObject;
            var clickedItem = (originalSource != null ? FindParent<TreeViewItem>(originalSource) : null) ?? item;
            
            _clickedTreeViewItem = clickedItem;
            _startPoint = e.GetPosition(null);

            if (item.DataContext is Volume && clickedItem == item)
            {
                if (originalSource != null)
                {
                    var button = FindParent<Button>(originalSource);
                    if (button == null)
                    {
                        e.Handled = true;
                    }
                }
                else
                {
                    e.Handled = true;
                }
            }
        }
    }

    private void TreeViewItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is TreeViewItem item && _clickedTreeViewItem != null && !_isDragOperation)
        {
            var originalSource = e.OriginalSource as DependencyObject;
            var clickedItem = (originalSource != null ? FindParent<TreeViewItem>(originalSource) : null) ?? item;
            
            if (item.DataContext is Volume && clickedItem == item)
            {
                if (originalSource != null)
                {
                    var button = FindParent<Button>(originalSource);
                    if (button != null)
                    {
                        _clickedTreeViewItem = null;
                        _isDragging = false;
                        return;
                    }
                }
                
                item.IsExpanded = !item.IsExpanded;
                item.IsSelected = true;
                e.Handled = true;
            }
            
            _clickedTreeViewItem = null;
            _isDragging = false;
        }
    }

    private void TreeViewItem_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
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
                var treeViewItem = _clickedTreeViewItem;
                _draggedItem = treeViewItem.DataContext;
                _draggedTreeViewItem = treeViewItem;
                _isDragOperation = true;
                
                var border = treeViewItem.Template?.FindName("Bd", treeViewItem) as Border;
                if (border != null)
                {
                    var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(0.5, TimeSpan.FromMilliseconds(200));
                    border.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
                }
                
                DragDrop.DoDragDrop(treeViewItem, _draggedItem, DragDropEffects.Move);
                
                if (border != null)
                {
                    var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(1.0, TimeSpan.FromMilliseconds(200));
                    border.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
                }
                
                _draggedItem = null;
                _draggedTreeViewItem = null;
                _clickedTreeViewItem = null;
                _isDragging = false;
                _isDragOperation = false;
                
                ClearAllDropIndicators();
            }
        }
    }

    private void TreeViewItem_DragOver(object sender, DragEventArgs e)
    {
        if (sender is not TreeViewItem targetItem)
            return;

        var targetDataContext = targetItem.DataContext;
        if (targetDataContext == null || _draggedItem == null)
            return;

        if (targetDataContext == _draggedItem)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        var position = e.GetPosition(targetItem);
        var dropPosition = GetDropPosition(targetItem, position);
        
        ShowDropIndicator(targetItem, dropPosition);

        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void TreeViewItem_Drop(object sender, DragEventArgs e)
    {
        if (sender is not TreeViewItem targetItem || _draggedItem == null)
            return;

        var targetDataContext = targetItem.DataContext;
        if (targetDataContext == null)
            return;

        try
        {
            ClearAllDropIndicators();
            
            if (_draggedItem is Volume draggedVolume && targetDataContext is Volume targetVolume)
            {
                var dropPosition = GetDropPosition(targetItem, e.GetPosition(targetItem));
                HandleVolumeReorder(draggedVolume, targetVolume, targetItem, e, dropPosition);
            }
            else if (_draggedItem is Chapter draggedChapter && targetDataContext is Chapter targetChapter)
            {
                HandleChapterReorder(draggedChapter, targetChapter, targetItem, e);
            }
            else if (_draggedItem is Chapter draggedChapter2 && targetDataContext is Volume targetVolume2)
            {
                HandleChapterToVolume(draggedChapter2, targetVolume2, targetItem, e);
            }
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

    private void TreeViewItem_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is TreeViewItem item)
        {
            HideDropIndicator(item);
        }
    }

    private void TreeViewItem_GiveFeedback(object sender, GiveFeedbackEventArgs e)
    {
        if (e.Effects.HasFlag(DragDropEffects.Move))
        {
            e.UseDefaultCursors = false;
            Mouse.SetCursor(Cursors.Hand);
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
        if (_volumes == null) return;
        
        foreach (var volume in _volumes)
        {
            var volumeItem = FindTreeViewItem(TreeViewControl, volume);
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

    private void HandleVolumeReorder(Volume draggedVolume, Volume targetVolume, TreeViewItem targetItem, DragEventArgs e, DropPosition position)
    {
        if (_volumes == null) return;
        
        var draggedIndex = _volumes.IndexOf(draggedVolume);
        var targetIndex = _volumes.IndexOf(targetVolume);

        if (draggedIndex == targetIndex) return;

        _volumes.RemoveAt(draggedIndex);

        if (draggedIndex < targetIndex)
        {
            targetIndex--;
        }

        if (position == DropPosition.Bottom)
        {
            targetIndex++;
        }

        _volumes.Insert(targetIndex, draggedVolume);
    }

    private void HandleChapterReorder(Chapter draggedChapter, Chapter targetChapter, TreeViewItem targetItem, DragEventArgs e)
    {
        var parentVolume = FindParentVolume(draggedChapter);
        var targetParentVolume = FindParentVolume(targetChapter);

        if (parentVolume == null || targetParentVolume == null) return;
        
        if (parentVolume != targetParentVolume) 
        {
            HandleChapterToVolume(draggedChapter, targetParentVolume, targetItem, e);
            return;
        }

        var draggedIndex = parentVolume.Chapters.IndexOf(draggedChapter);
        var targetIndex = parentVolume.Chapters.IndexOf(targetChapter);

        if (draggedIndex == targetIndex) return;

        var position = GetDropPosition(targetItem, e.GetPosition(targetItem));

        parentVolume.Chapters.RemoveAt(draggedIndex);

        if (draggedIndex < targetIndex)
        {
            targetIndex--;
        }

        if (position == DropPosition.Bottom)
        {
            targetIndex++;
        }

        parentVolume.Chapters.Insert(targetIndex, draggedChapter);
    }

    private void HandleChapterToVolume(Chapter draggedChapter, Volume targetVolume, TreeViewItem targetItem, DragEventArgs e)
    {
        var sourceVolume = FindParentVolume(draggedChapter);
        if (sourceVolume == null) return;

        if (sourceVolume == targetVolume) return;

        sourceVolume.Chapters.Remove(draggedChapter);

        var position = GetDropPosition(targetItem, e.GetPosition(targetItem));
        
        if (targetItem.DataContext is Chapter targetChapter)
        {
            var targetChapterIndex = targetVolume.Chapters.IndexOf(targetChapter);
            
            if (targetChapterIndex >= 0)
            {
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
                targetVolume.Chapters.Add(draggedChapter);
            }
        }
        else
        {
            targetVolume.Chapters.Add(draggedChapter);
        }

        ExpandVolume(targetVolume);
    }

    private Volume? FindParentVolume(Chapter chapter)
    {
        if (_volumes == null) return null;
        
        foreach (var volume in _volumes)
        {
            if (volume.Chapters.Contains(chapter))
            {
                return volume;
            }
        }
        return null;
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

    // Context menu event handlers
    private void AddChapterToVolume_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume volume)
        {
            var newChapter = new Chapter { Title = $"Chapter {volume.Chapters.Count + 1}" };
            volume.Chapters.Add(newChapter);
            
            ExpandVolume(volume);
            SelectChapter(newChapter);
            ChapterAdded?.Invoke(this, newChapter);
        }
    }

    private void QuickAddChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Volume volume)
        {
            var newChapter = new Chapter { Title = $"Chapter {volume.Chapters.Count + 1}" };
            volume.Chapters.Add(newChapter);
            
            ExpandVolume(volume);
            SelectChapter(newChapter);
            ChapterAdded?.Invoke(this, newChapter);
        }
    }

    private void RenameVolume_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume volume)
        {
            VolumeRenamed?.Invoke(this, volume);
        }
    }

    private void DeleteVolume_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Volume volume)
        {
            VolumeDeleted?.Invoke(this, volume);
        }
    }

    private void RenameChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chapter)
        {
            ChapterRenamed?.Invoke(this, chapter);
        }
    }

    private void DeleteChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chapter)
        {
            ChapterDeleted?.Invoke(this, chapter);
        }
    }

    private void DuplicateChapter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Chapter chapter)
        {
            ChapterDuplicated?.Invoke(this, chapter);
        }
    }
}

