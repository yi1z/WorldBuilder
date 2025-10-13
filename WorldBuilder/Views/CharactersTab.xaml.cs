using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Documents;
using WorldBuilder.Models;
using WorldBuilder.Services;

namespace WorldBuilder.Views;

/// <summary>
/// Characters Tab for managing character information
/// </summary>
public partial class CharactersTab : UserControl
{
    private readonly ObservableCollection<Character> _characters = new();
    private readonly ObservableCollection<CharacterFolder> _folders = new();
    private readonly CharacterTemplateService _templateService;
    private Character? _selectedCharacter;
    private bool _isUpdatingCharacter = false;
    
    // Drag and drop
    private Point _dragStartPoint;
    private bool _isDragging = false;
    private object? _draggedItem = null;
    private AdornerLayer? _adornerLayer;
    private DragAdorner? _dragAdorner;

    public event EventHandler? DataChanged;
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public CharactersTab()
    {
        InitializeComponent();
        _templateService = new CharacterTemplateService();
        
        // Wire up loaded event to initialize controls after they're ready
        this.Loaded += CharactersTab_Loaded;
    }

    private void CharactersTab_Loaded(object sender, RoutedEventArgs e)
    {
        // Initialize controls now that they're loaded
        CharacterListBox.ItemsSource = _characters;
        FolderListBox.ItemsSource = _folders;
        
        // Load templates (ItemTemplate is already defined in XAML)
        TemplateComboBox.ItemsSource = _templateService.GetAllTemplates();
        
        // Wire up navigation bar events
        NavigationBar.SetActiveTab(1); // Characters tab
        NavigationBar.NavigateToTab += (s, args) => NavigateToTab?.Invoke(s, args);
        NavigationBar.NavigateToDashboard += (s, args) => NavigateToDashboard?.Invoke(s, args);
        NavigationBar.ShowBookInfo += (s, args) => ShowBookInfo?.Invoke(s, args);
        
        // Update character count
        UpdateCharacterCount();
    }

    public void LoadCharacters(List<Character> characters)
    {
        _characters.Clear();
        foreach (var character in characters)
        {
            _characters.Add(character);
        }
        UpdateCharacterCount();
    }

    public void LoadFolders(List<CharacterFolder> folders)
    {
        _folders.Clear();
        foreach (var folder in folders)
        {
            _folders.Add(folder);
        }
    }

    public List<Character> GetCharacters()
    {
        return _characters.ToList();
    }

    public List<CharacterFolder> GetFolders()
    {
        return _folders.ToList();
    }

    public List<Character> GetAllCharacters()
    {
        var allCharacters = new List<Character>();
        allCharacters.AddRange(_characters);
        
        foreach (var folder in _folders)
        {
            allCharacters.AddRange(folder.GetAllCharacters());
        }
        
        return allCharacters;
    }

    #region Character Methods

    private void AddCharacter_Click(object sender, RoutedEventArgs e)
    {
        var newCharacter = new Character { Name = "New Character" };
        _characters.Add(newCharacter);
        SelectCharacter(newCharacter);
        UpdateCharacterCount();
        OnDataChanged();
    }

    private void CharacterItem_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is Character character)
        {
            SelectCharacter(character);
        }
    }

    private void DeleteCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is Character character)
        {
            _characters.Remove(character);
            if (_selectedCharacter == character)
            {
                ClearAllFields();
            }
            UpdateCharacterCount();
            OnDataChanged();
        }
    }

    private void SelectCharacter(Character character)
    {
        _selectedCharacter = character;
        _isUpdatingCharacter = true;
        CharacterNameTextBox.Text = character.Name;
        EntriesListBox.ItemsSource = character.Entries;
        _isUpdatingCharacter = false;
    }

    private void ClearAllFields()
    {
        _selectedCharacter = null;
        CharacterNameTextBox.Clear();
        EntriesListBox.ItemsSource = null;
    }

    private void CharacterName_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingCharacter && _selectedCharacter != null)
        {
            _selectedCharacter.Name = CharacterNameTextBox.Text;
            OnDataChanged();
        }
    }

    private void AddEntry_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCharacter != null)
        {
            var newEntry = new CharacterEntry { Label = "New Entry", Value = "" };
            _selectedCharacter.Entries.Add(newEntry);
            OnDataChanged();
        }
    }

    private void DeleteEntry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is CharacterEntry entry && _selectedCharacter != null)
        {
            _selectedCharacter.Entries.Remove(entry);
            OnDataChanged();
        }
    }

    private void ApplyTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (TemplateComboBox.SelectedItem is CharacterTemplate template && _selectedCharacter != null)
        {
            template.ApplyTo(_selectedCharacter);
            EntriesListBox.ItemsSource = null;
            EntriesListBox.ItemsSource = _selectedCharacter.Entries;
            OnDataChanged();
        }
    }

    #endregion

    #region Folder Methods

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var newFolder = new CharacterFolder { Name = "New Folder" };
        _folders.Add(newFolder);
        OnDataChanged();
    }

    private void AddSubfolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is CharacterFolder parentFolder)
        {
            var newFolder = new CharacterFolder { Name = "New Folder" };
            parentFolder.Subfolders.Add(newFolder);
            OnDataChanged();
        }
    }

    private void FolderItem_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is CharacterFolder folder)
        {
            // Toggle folder expansion (this is a simple implementation)
            // In a more sophisticated UI, you'd use a proper tree control
            ToggleFolderExpansion(folder);
        }
    }

    private void ToggleFolderExpansion(CharacterFolder folder)
    {
        // This is a placeholder - in a real implementation with TreeView,
        // you'd use IsExpanded property. For now, we'll just clear selection
        ClearAllFields();
    }

    private void DeleteFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is CharacterFolder folder)
        {
            // Remove from root folders
            if (_folders.Contains(folder))
            {
                _folders.Remove(folder);
            }
            else
            {
                // Remove from parent folder
                RemoveFolderFromParent(folder, _folders);
            }
            
            UpdateCharacterCount();
            OnDataChanged();
        }
    }

    private bool RemoveFolderFromParent(CharacterFolder folder, ObservableCollection<CharacterFolder> parentCollection)
    {
        if (parentCollection.Contains(folder))
        {
            parentCollection.Remove(folder);
            return true;
        }

        foreach (var subfolder in parentCollection)
        {
            if (RemoveFolderFromParent(folder, subfolder.Subfolders))
            {
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Drag and Drop

    private void CharacterItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is Character character)
        {
            _dragStartPoint = e.GetPosition(null);
            _draggedItem = character;
            _isDragging = false;
        }
    }

    private void CharacterItem_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && _draggedItem != null)
        {
            Point currentPoint = e.GetPosition(null);
            Vector diff = _dragStartPoint - currentPoint;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                if (!_isDragging)
                {
                    _isDragging = true;
                    
                    // Create drag adorner
                    _adornerLayer = AdornerLayer.GetAdornerLayer((Border)sender);
                    if (_adornerLayer != null)
                    {
                        _dragAdorner = new DragAdorner((Border)sender, _draggedItem);
                        _adornerLayer.Add(_dragAdorner);
                    }
                    
                    // Create DataObject with the dragged item
                    var dataObject = new DataObject();
                    dataObject.SetData(typeof(Character), _draggedItem);
                    
                    // Start drag operation
                    DragDrop.DoDragDrop((Border)sender, dataObject, DragDropEffects.Move);
                    
                    // Clean up adorner
                    if (_adornerLayer != null && _dragAdorner != null)
                    {
                        _adornerLayer.Remove(_dragAdorner);
                    }
                    
                    _isDragging = false;
                    _draggedItem = null;
                }
            }
        }
    }

    private void FolderItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.Tag is CharacterFolder folder)
        {
            _dragStartPoint = e.GetPosition(null);
            _draggedItem = folder;
            _isDragging = false;
        }
    }

    private void FolderItem_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && _draggedItem != null)
        {
            Point currentPoint = e.GetPosition(null);
            Vector diff = _dragStartPoint - currentPoint;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                if (!_isDragging)
                {
                    _isDragging = true;
                    
                    // Create drag adorner
                    _adornerLayer = AdornerLayer.GetAdornerLayer((Border)sender);
                    if (_adornerLayer != null)
                    {
                        _dragAdorner = new DragAdorner((Border)sender, _draggedItem);
                        _adornerLayer.Add(_dragAdorner);
                    }
                    
                    // Create DataObject with the dragged item
                    var dataObject = new DataObject();
                    dataObject.SetData(typeof(CharacterFolder), _draggedItem);
                    
                    // Start drag operation
                    DragDrop.DoDragDrop((Border)sender, dataObject, DragDropEffects.Move);
                    
                    // Clean up adorner
                    if (_adornerLayer != null && _dragAdorner != null)
                    {
                        _adornerLayer.Remove(_dragAdorner);
                    }
                    
                    _isDragging = false;
                    _draggedItem = null;
                }
            }
        }
    }

    private void FolderItem_DragOver(object sender, DragEventArgs e)
    {
        // Update adorner position
        if (_dragAdorner != null)
        {
            _dragAdorner.UpdatePosition(e.GetPosition(this));
        }
        
        if (sender is Border border && border.Tag is CharacterFolder targetFolder)
        {
            object? draggedItem = e.Data.GetData(typeof(Character));
            if (draggedItem == null)
                draggedItem = e.Data.GetData(typeof(CharacterFolder));

            // Don't allow dropping on itself
            if (draggedItem == targetFolder)
            {
                e.Effects = DragDropEffects.None;
                border.Background = System.Windows.Media.Brushes.Transparent;
                return;
            }

            // Don't allow dropping a folder into its own descendant
            if (draggedItem is CharacterFolder draggedFolder)
            {
                if (IsDescendantOf(targetFolder, draggedFolder))
                {
                    e.Effects = DragDropEffects.None;
                    border.Background = System.Windows.Media.Brushes.Transparent;
                    return;
                }
            }

            e.Effects = DragDropEffects.Move;
            border.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(100, 100, 200, 255));
            e.Handled = true;
        }
    }

    private void FolderItem_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is Border border)
        {
            border.Background = System.Windows.Media.Brushes.Transparent;
        }
    }

    private void FolderItem_Drop(object sender, DragEventArgs e)
    {
        if (sender is Border border && border.Tag is CharacterFolder targetFolder)
        {
            border.Background = System.Windows.Media.Brushes.Transparent;
            
            object? draggedItem = e.Data.GetData(typeof(Character));
            if (draggedItem is Character character)
            {
                MoveCharacterToFolder(character, targetFolder);
            }
            else
            {
                draggedItem = e.Data.GetData(typeof(CharacterFolder));
                if (draggedItem is CharacterFolder draggedFolder)
                {
                    MoveFolderToFolder(draggedFolder, targetFolder);
                }
            }
        }
    }

    private void RootLevel_DragOver(object sender, DragEventArgs e)
    {
        // Update adorner position
        if (_dragAdorner != null)
        {
            _dragAdorner.UpdatePosition(e.GetPosition(this));
        }
        
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void RootLevel_Drop(object sender, DragEventArgs e)
    {
        object? draggedItem = e.Data.GetData(typeof(Character));
        if (draggedItem is Character character)
        {
            MoveCharacterToRoot(character);
        }
        else
        {
            draggedItem = e.Data.GetData(typeof(CharacterFolder));
            if (draggedItem is CharacterFolder draggedFolder)
            {
                MoveFolderToRoot(draggedFolder);
            }
        }
    }

    private void MoveCharacterToFolder(Character character, CharacterFolder targetFolder)
    {
        // Remove from current location
        if (_characters.Contains(character))
        {
            _characters.Remove(character);
        }
        else
        {
            RemoveCharacterFromParent(character, _folders);
        }

        // Add to target folder
        if (!targetFolder.Characters.Contains(character))
        {
            targetFolder.Characters.Add(character);
        }

        UpdateCharacterCount();
        OnDataChanged();
    }

    private void MoveCharacterToRoot(Character character)
    {
        // Remove from current location
        RemoveCharacterFromParent(character, _folders);

        // Add to root
        if (!_characters.Contains(character))
        {
            _characters.Add(character);
        }

        UpdateCharacterCount();
        OnDataChanged();
    }

    private void MoveFolderToFolder(CharacterFolder draggedFolder, CharacterFolder targetFolder)
    {
        // Remove from current location
        if (_folders.Contains(draggedFolder))
        {
            _folders.Remove(draggedFolder);
        }
        else
        {
            RemoveFolderFromParent(draggedFolder, _folders);
        }

        // Add to target folder
        if (!targetFolder.Subfolders.Contains(draggedFolder))
        {
            targetFolder.Subfolders.Add(draggedFolder);
        }

        OnDataChanged();
    }

    private void MoveFolderToRoot(CharacterFolder draggedFolder)
    {
        // Remove from current location
        RemoveFolderFromParent(draggedFolder, _folders);

        // Add to root
        if (!_folders.Contains(draggedFolder))
        {
            _folders.Add(draggedFolder);
        }

        OnDataChanged();
    }

    private bool RemoveCharacterFromParent(Character character, ObservableCollection<CharacterFolder> parentCollection)
    {
        foreach (var folder in parentCollection)
        {
            if (folder.Characters.Contains(character))
            {
                folder.Characters.Remove(character);
                return true;
            }

            if (RemoveCharacterFromParent(character, folder.Subfolders))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsDescendantOf(CharacterFolder ancestor, CharacterFolder potentialDescendant)
    {
        foreach (var subfolder in ancestor.Subfolders)
        {
            if (subfolder == potentialDescendant)
                return true;
            
            if (IsDescendantOf(subfolder, potentialDescendant))
                return true;
        }

        return false;
    }

    #endregion

    private void UpdateCharacterCount()
    {
        var count = GetAllCharacters().Count;
        CharacterCountText.Text = count == 1 ? "1 character" : $"{count} characters";
    }

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

