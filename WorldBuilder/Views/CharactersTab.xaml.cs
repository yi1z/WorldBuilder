using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Characters Tab for managing character information
/// </summary>
public partial class CharactersTab : UserControl
{
    private readonly ObservableCollection<Character> _characters = new();
    private readonly ObservableCollection<Character> _filteredCharacters = new();
    private Character? _currentCharacter = null;
    private bool _isUpdatingCharacter = false;

    public event EventHandler? DataChanged;
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public CharactersTab()
    {
        InitializeComponent();
        CharacterListBox.ItemsSource = _filteredCharacters;
        
        // Wire up navigation bar events
        NavigationBar.SetActiveTab(1); // Characters tab
        NavigationBar.NavigateToTab += (s, e) => NavigateToTab?.Invoke(s, e);
        NavigationBar.NavigateToDashboard += (s, e) => NavigateToDashboard?.Invoke(s, e);
        NavigationBar.ShowBookInfo += (s, e) => ShowBookInfo?.Invoke(s, e);
        
        UpdateEmptyState();
        UpdateCharacterCount();
    }

    public void LoadCharacters(List<Character> characters)
    {
        _characters.Clear();
        _filteredCharacters.Clear();
        foreach (var character in characters)
        {
            _characters.Add(character);
            _filteredCharacters.Add(character);
        }
        UpdateEmptyState();
        UpdateCharacterCount();
    }

    public List<Character> GetCharacters()
    {
        return _characters.ToList();
    }

    #region Character Methods

    private void AddCharacter_Click(object sender, RoutedEventArgs e)
    {
        var newCharacter = new Character { Name = $"Character {_characters.Count + 1}" };
        _characters.Add(newCharacter);
        
        // Update filtered list if search is empty
        if (string.IsNullOrWhiteSpace(SearchTextBox.Text))
        {
            _filteredCharacters.Add(newCharacter);
        }
        
        CharacterListBox.SelectedItem = newCharacter;
        UpdateEmptyState();
        UpdateCharacterCount();
        OnDataChanged();
    }

    private void DeleteCharacter_Click(object sender, RoutedEventArgs e)
    {
        Character? character = null;
        
        // Try to get character from context menu or selected item
        if (sender is MenuItem menuItem && menuItem.DataContext is Character ch)
        {
            character = ch;
        }
        else if (CharacterListBox.SelectedItem is Character selectedChar)
        {
            character = selectedChar;
        }

        if (character != null)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete '{character.Name}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _characters.Remove(character);
                _filteredCharacters.Remove(character);
                ClearCharacterEditor();
                UpdateEmptyState();
                UpdateCharacterCount();
                OnDataChanged();
            }
        }
    }

    private void RenameCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Character character)
        {
            var dialog = new TextInputDialog("Rename Character", "Character Name:", character.Name)
            {
                Owner = Window.GetWindow(this)
            };
            
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                character.Name = dialog.InputText;
                if (_currentCharacter == character)
                {
                    _isUpdatingCharacter = true;
                    CharacterNameTextBox.Text = character.Name;
                    _isUpdatingCharacter = false;
                }
                OnDataChanged();
            }
        }
    }

    private void DuplicateCharacter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem && menuItem.DataContext is Character character)
        {
            var duplicatedCharacter = new Character
            {
                Name = $"{character.Name} (Copy)",
                Role = character.Role,
                Age = character.Age,
                Appearance = character.Appearance,
                Personality = character.Personality,
                Backstory = character.Backstory,
                Goals = character.Goals,
                Notes = character.Notes
            };
            
            // Copy custom fields
            foreach (var field in character.CustomFields)
            {
                duplicatedCharacter.CustomFields.Add(new CharacterField
                {
                    Label = field.Label,
                    Value = field.Value
                });
            }
            
            var index = _characters.IndexOf(character);
            _characters.Insert(index + 1, duplicatedCharacter);
            
            // Update filtered list if search is empty or character matches search
            var searchText = SearchTextBox.Text?.ToLower() ?? "";
            if (string.IsNullOrWhiteSpace(searchText) || 
                duplicatedCharacter.Name.ToLower().Contains(searchText) ||
                duplicatedCharacter.Role.ToLower().Contains(searchText))
            {
                var filteredIndex = _filteredCharacters.IndexOf(character);
                if (filteredIndex >= 0)
                {
                    _filteredCharacters.Insert(filteredIndex + 1, duplicatedCharacter);
                }
                else
                {
                    _filteredCharacters.Add(duplicatedCharacter);
                }
            }
            
            CharacterListBox.SelectedItem = duplicatedCharacter;
            UpdateCharacterCount();
            OnDataChanged();
        }
    }

    private void CharacterListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CharacterListBox.SelectedItem is Character character)
        {
            LoadCharacterWithAnimation(character);
        }
        else
        {
            ClearCharacterEditor();
        }
    }

    private void LoadCharacterWithAnimation(Character character)
    {
        _currentCharacter = character;
        _isUpdatingCharacter = true;

        // Hide empty state and show character header
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        CharacterHeaderPanel.Visibility = Visibility.Visible;
        CharacterDetailsScrollViewer.Visibility = Visibility.Visible;
        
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
        
        Storyboard.SetTarget(fadeOut, CharacterDetailsGrid);
        Storyboard.SetTargetProperty(fadeOut, new PropertyPath(UIElement.OpacityProperty));
        storyboard.Children.Add(fadeOut);

        storyboard.Completed += (s, e) =>
        {
            // Update content
            CharacterNameTextBox.Text = character.Name;
            
            // Set DataContext to the character for data binding
            CharacterFieldsContainer.DataContext = character;
            
            // Wire up text changed events for all text boxes
            WireUpTextBoxEvents(character);
            
            // Build custom fields section
            BuildCustomFieldsSection(character);
            
            // Fade in
            var fadeIn = new Storyboard();
            var fadeInAnim = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            
            Storyboard.SetTarget(fadeInAnim, CharacterDetailsGrid);
            Storyboard.SetTargetProperty(fadeInAnim, new PropertyPath(UIElement.OpacityProperty));
            fadeIn.Children.Add(fadeInAnim);
            
            fadeIn.Begin();
            _isUpdatingCharacter = false;
        };

        storyboard.Begin();
    }
    
    private void WireUpTextBoxEvents(Character character)
    {
        // Wire up all text box events
        RoleTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Role = RoleTextBox.Text; OnDataChanged(); }
        };
        
        AgeTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Age = AgeTextBox.Text; OnDataChanged(); }
        };
        
        AppearanceTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Appearance = AppearanceTextBox.Text; OnDataChanged(); }
        };
        
        PersonalityTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Personality = PersonalityTextBox.Text; OnDataChanged(); }
        };
        
        BackstoryTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Backstory = BackstoryTextBox.Text; OnDataChanged(); }
        };
        
        GoalsTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Goals = GoalsTextBox.Text; OnDataChanged(); }
        };
        
        NotesTextBox.TextChanged += (s, e) => {
            if (!_isUpdatingCharacter) { character.Notes = NotesTextBox.Text; OnDataChanged(); }
        };
    }

    private void BuildCustomFieldsSection(Character character)
    {
        // Find or create custom fields section
        Border? customFieldsBorder = null;
        
        // Check if custom fields section already exists
        foreach (UIElement child in CharacterFieldsContainer.Children)
        {
            if (child is Border border && border.Name == "CustomFieldsBorder")
            {
                customFieldsBorder = border;
                break;
            }
        }
        
        // If it doesn't exist, create it
        if (customFieldsBorder == null)
        {
            customFieldsBorder = new Border
            {
                Name = "CustomFieldsBorder",
                Background = (Brush)FindResource("Color.Gray.50"),
                BorderBrush = (Brush)FindResource("Color.Gray.200"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(20),
                Margin = new Thickness(0, 16, 0, 0)
            };
            
            var stackPanel = new StackPanel();
            
            // Header
            var headerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 16)
            };
            
            var iconControl = new PackIcon
            {
                Kind = PackIconKind.FormTextbox,
                Width = 20,
                Height = 20,
                Foreground = (Brush)FindResource("Color.Gray.700"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            
            var titleBlock = new TextBlock
            {
                Text = "Custom Fields",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("Color.Gray.800"),
                VerticalAlignment = VerticalAlignment.Center
            };
            
            headerPanel.Children.Add(iconControl);
            headerPanel.Children.Add(titleBlock);
            stackPanel.Children.Add(headerPanel);
            
            // Custom Fields Section
            var customFieldsSection = new CustomFieldsSection
            {
                Fields = character.CustomFields
            };
            customFieldsSection.AddFieldRequested += (s, e) => AddCustomField_Click(s, e);
            customFieldsSection.DeleteFieldRequested += (s, e) => {
                if (s is CharacterField field)
                {
                    character.CustomFields.Remove(field);
                    OnDataChanged();
                }
            };
            
            stackPanel.Children.Add(customFieldsSection);
            customFieldsBorder.Child = stackPanel;
            
            // Add to container (after the main grid)
            CharacterFieldsContainer.Children.Add(customFieldsBorder);
        }
    }

    private void ClearCharacterEditor()
    {
        _currentCharacter = null;
        _isUpdatingCharacter = true;
        
        CharacterNameTextBox.Clear();
        
        // Clear DataContext
        CharacterFieldsContainer.DataContext = null;
        
        // Remove custom fields section if it exists
        var customFieldsBorder = CharacterFieldsContainer.Children
            .OfType<Border>()
            .FirstOrDefault(b => b.Name == "CustomFieldsBorder");
        if (customFieldsBorder != null)
        {
            CharacterFieldsContainer.Children.Remove(customFieldsBorder);
        }
        
        // Hide character header and details
        CharacterHeaderPanel.Visibility = Visibility.Collapsed;
        CharacterDetailsScrollViewer.Visibility = Visibility.Collapsed;
        
        // Show empty state
        EmptyStatePanel.Visibility = Visibility.Visible;
        
        _isUpdatingCharacter = false;
    }

    private void UpdateEmptyState()
    {
        if (_currentCharacter == null)
        {
            EmptyStatePanel.Visibility = Visibility.Visible;
            CharacterHeaderPanel.Visibility = Visibility.Collapsed;
            CharacterDetailsScrollViewer.Visibility = Visibility.Collapsed;
            
            if (_characters.Count == 0)
            {
                EmptyStateTitle.Text = "No characters yet";
                EmptyStateMessage.Text = "Click 'Add Character' to create your first character";
            }
            else
            {
                EmptyStateTitle.Text = "No character selected";
                EmptyStateMessage.Text = "Select a character from the sidebar or create a new one";
            }
        }
        else
        {
            EmptyStatePanel.Visibility = Visibility.Collapsed;
            CharacterHeaderPanel.Visibility = Visibility.Visible;
            CharacterDetailsScrollViewer.Visibility = Visibility.Visible;
        }
    }

    private void UpdateCharacterCount()
    {
        var count = _characters.Count;
        CharacterCountText.Text = $"{count} character{(count != 1 ? "s" : "")}";
    }

    #endregion

    #region Field Update Methods

    private void CharacterName_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingCharacter && _currentCharacter != null)
        {
            var newName = CharacterNameTextBox.Text;
            
            if (string.IsNullOrWhiteSpace(newName))
            {
                return;
            }
            
            if (_currentCharacter.Name != newName)
            {
                _currentCharacter.Name = newName;
                OnDataChanged();
            }
        }
    }

    #endregion

    #region Custom Fields

    private void AddCustomField_Click(object sender, RoutedEventArgs e)
    {
        if (_currentCharacter != null)
        {
            var dialog = new TextInputDialog("New Custom Field", "Field Label:", "")
            {
                Owner = Window.GetWindow(this)
            };
            
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                var newField = new CharacterField
                {
                    Label = dialog.InputText,
                    Value = ""
                };
                
                _currentCharacter.CustomFields.Add(newField);
                OnDataChanged();
            }
        }
    }

    private void DeleteCustomField_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is CharacterField field && _currentCharacter != null)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete the field '{field.Label}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _currentCharacter.CustomFields.Remove(field);
                OnDataChanged();
            }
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
        
        _filteredCharacters.Clear();
        
        if (string.IsNullOrWhiteSpace(searchText))
        {
            // Show all characters
            foreach (var character in _characters)
            {
                _filteredCharacters.Add(character);
            }
        }
        else
        {
            // Filter based on search
            foreach (var character in _characters)
            {
                if (character.Name.ToLower().Contains(searchText) ||
                    character.Role.ToLower().Contains(searchText))
                {
                    _filteredCharacters.Add(character);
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

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

