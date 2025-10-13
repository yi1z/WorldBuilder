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

