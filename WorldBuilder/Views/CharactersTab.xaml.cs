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
    }

    public void LoadCharacters(List<Character> characters)
    {
        _characters.Clear();
        foreach (var character in characters)
        {
            _characters.Add(character);
        }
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
        CharacterListBox.SelectedItem = newCharacter;
        OnDataChanged();
    }

    private void DeleteCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (CharacterListBox.SelectedItem is Character character)
        {
            _characters.Remove(character);
            CharacterNameTextBox.Clear();
            CharacterDescriptionTextBox.Clear();
            OnDataChanged();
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
            OnDataChanged();
        }
    }

    private void CharacterDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingCharacter && CharacterListBox.SelectedItem is Character character)
        {
            character.Description = CharacterDescriptionTextBox.Text;
            OnDataChanged();
        }
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

