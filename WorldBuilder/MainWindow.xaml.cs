using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WorldBuilder.Models;

namespace WorldBuilder;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private ObservableCollection<Volume> _volumes = new();
    private ObservableCollection<Character> _characters = new();
    private ObservableCollection<PlotPoint> _plotPoints = new();
    private ObservableCollection<Setting> _settings = new();
    
    private Chapter? _currentChapter = null;
    private bool _isUpdatingChapter = false;
    private bool _isUpdatingCharacter = false;
    private bool _isUpdatingPlotPoint = false;
    private bool _isUpdatingSetting = false;

    public MainWindow()
    {
        InitializeComponent();
        InitializeCollections();
    }

    private void InitializeCollections()
    {
        StructureTreeView.ItemsSource = _volumes;
        CharacterListBox.ItemsSource = _characters;
        PlotPointListBox.ItemsSource = _plotPoints;
        SettingListBox.ItemsSource = _settings;
    }

    #region Volume and Chapter Methods

    private void AddVolume_Click(object sender, RoutedEventArgs e)
    {
        var newVolume = new Volume { Title = $"Volume {_volumes.Count + 1}" };
        _volumes.Add(newVolume);
        
        // Expand the newly added volume
        ExpandTreeViewItem(newVolume);
    }

    private void DeleteVolume_Click(object sender, RoutedEventArgs e)
    {
        var selectedItem = StructureTreeView.SelectedItem;
        
        if (selectedItem is Volume volume)
        {
            _volumes.Remove(volume);
            ClearChapterEditor();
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
        }
    }

    private void DeleteChapter_Click(object sender, RoutedEventArgs e)
    {
        var selectedItem = StructureTreeView.SelectedItem;

        if (selectedItem is Chapter chapter)
        {
            var parentVolume = FindParentVolume(chapter);
            if (parentVolume != null)
            {
                parentVolume.Chapters.Remove(chapter);
                if (_currentChapter == chapter)
                {
                    ClearChapterEditor();
                }
            }
        }
    }

    private void StructureTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is Chapter chapter)
        {
            LoadChapter(chapter);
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
        }
    }

    private void ChapterContent_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingChapter && _currentChapter != null)
        {
            _currentChapter.Content = MainWritingTextBox.Text;
        }
    }

    private void LoadChapter(Chapter chapter)
    {
        _currentChapter = chapter;
        _isUpdatingChapter = true;
        
        ChapterTitleTextBox.Text = chapter.Title;
        MainWritingTextBox.Text = chapter.Content;
        ChapterTitleTextBox.IsEnabled = true;
        MainWritingTextBox.IsEnabled = true;
        
        _isUpdatingChapter = false;
    }

    private void ClearChapterEditor()
    {
        _currentChapter = null;
        _isUpdatingChapter = true;
        
        ChapterTitleTextBox.Clear();
        MainWritingTextBox.Clear();
        ChapterTitleTextBox.IsEnabled = false;
        MainWritingTextBox.IsEnabled = false;
        
        _isUpdatingChapter = false;
    }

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

    #region Character Methods

    private void AddCharacter_Click(object sender, RoutedEventArgs e)
    {
        var newCharacter = new Character { Name = "New Character" };
        _characters.Add(newCharacter);
        CharacterListBox.SelectedItem = newCharacter;
    }

    private void DeleteCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (CharacterListBox.SelectedItem is Character character)
        {
            _characters.Remove(character);
            CharacterNameTextBox.Clear();
            CharacterDescriptionTextBox.Clear();
        }
    }

    private void CharacterListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CharacterListBox.SelectedItem is Character character)
        {
            _isUpdatingCharacter = true;
            CharacterNameTextBox.Text = character.Name;
            CharacterDescriptionTextBox.Text = character.Description;
            _isUpdatingCharacter = false;
        }
        else
        {
            CharacterNameTextBox.Clear();
            CharacterDescriptionTextBox.Clear();
        }
    }

    private void CharacterName_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingCharacter && CharacterListBox.SelectedItem is Character character)
        {
            character.Name = CharacterNameTextBox.Text;
        }
    }

    private void CharacterDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingCharacter && CharacterListBox.SelectedItem is Character character)
        {
            character.Description = CharacterDescriptionTextBox.Text;
        }
    }

    #endregion

    #region Plot Point Methods

    private void AddPlotPoint_Click(object sender, RoutedEventArgs e)
    {
        var newPlotPoint = new PlotPoint { Title = "New Plot Point" };
        _plotPoints.Add(newPlotPoint);
        PlotPointListBox.SelectedItem = newPlotPoint;
    }

    private void DeletePlotPoint_Click(object sender, RoutedEventArgs e)
    {
        if (PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            _plotPoints.Remove(plotPoint);
            PlotPointTitleTextBox.Clear();
            PlotPointDescriptionTextBox.Clear();
        }
    }

    private void PlotPointListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            _isUpdatingPlotPoint = true;
            PlotPointTitleTextBox.Text = plotPoint.Title;
            PlotPointDescriptionTextBox.Text = plotPoint.Description;
            _isUpdatingPlotPoint = false;
        }
        else
        {
            PlotPointTitleTextBox.Clear();
            PlotPointDescriptionTextBox.Clear();
        }
    }

    private void PlotPointTitle_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingPlotPoint && PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            plotPoint.Title = PlotPointTitleTextBox.Text;
        }
    }

    private void PlotPointDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingPlotPoint && PlotPointListBox.SelectedItem is PlotPoint plotPoint)
        {
            plotPoint.Description = PlotPointDescriptionTextBox.Text;
        }
    }

    #endregion

    #region Setting Methods

    private void AddSetting_Click(object sender, RoutedEventArgs e)
    {
        var newSetting = new Setting { Name = "New Location" };
        _settings.Add(newSetting);
        SettingListBox.SelectedItem = newSetting;
    }

    private void DeleteSetting_Click(object sender, RoutedEventArgs e)
    {
        if (SettingListBox.SelectedItem is Setting setting)
        {
            _settings.Remove(setting);
            SettingNameTextBox.Clear();
            SettingDescriptionTextBox.Clear();
        }
    }

    private void SettingListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SettingListBox.SelectedItem is Setting setting)
        {
            _isUpdatingSetting = true;
            SettingNameTextBox.Text = setting.Name;
            SettingDescriptionTextBox.Text = setting.Description;
            _isUpdatingSetting = false;
        }
        else
        {
            SettingNameTextBox.Clear();
            SettingDescriptionTextBox.Clear();
        }
    }

    private void SettingName_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingSetting && SettingListBox.SelectedItem is Setting setting)
        {
            setting.Name = SettingNameTextBox.Text;
        }
    }

    private void SettingDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingSetting && SettingListBox.SelectedItem is Setting setting)
        {
            setting.Description = SettingDescriptionTextBox.Text;
        }
    }

    #endregion
}