using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Characters Tab for managing character information
/// </summary>
public partial class CharactersTab : UserControl
{
    private readonly ObservableCollection<Character> _characters = new();
    private Character? _selectedCharacter;
    private bool _isUpdatingCharacter = false;

    public event EventHandler? DataChanged;
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public CharactersTab()
    {
        InitializeComponent();
        CharacterListBox.ItemsSource = _characters;
        
        // Wire up navigation bar events
        NavigationBar.SetActiveTab(1); // Characters tab
        NavigationBar.NavigateToTab += (s, e) => NavigateToTab?.Invoke(s, e);
        NavigationBar.NavigateToDashboard += (s, e) => NavigateToDashboard?.Invoke(s, e);
        NavigationBar.ShowBookInfo += (s, e) => ShowBookInfo?.Invoke(s, e);
        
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

    public List<Character> GetCharacters()
    {
        return _characters.ToList();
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

    #endregion

    private void UpdateCharacterCount()
    {
        var count = _characters.Count;
        CharacterCountText.Text = count == 1 ? "1 character" : $"{count} characters";
    }

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

