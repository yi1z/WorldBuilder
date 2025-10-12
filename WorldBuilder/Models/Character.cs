using System.Collections.ObjectModel;
using System.ComponentModel;

namespace WorldBuilder.Models;

public class Character : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _role = string.Empty;
    private string _age = string.Empty;
    private string _appearance = string.Empty;
    private string _personality = string.Empty;
    private string _backstory = string.Empty;
    private string _goals = string.Empty;
    private string _notes = string.Empty;

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnPropertyChanged(nameof(Name));
        }
    }

    public string Role
    {
        get => _role;
        set
        {
            _role = value;
            OnPropertyChanged(nameof(Role));
        }
    }

    public string Age
    {
        get => _age;
        set
        {
            _age = value;
            OnPropertyChanged(nameof(Age));
        }
    }

    public string Appearance
    {
        get => _appearance;
        set
        {
            _appearance = value;
            OnPropertyChanged(nameof(Appearance));
        }
    }

    public string Personality
    {
        get => _personality;
        set
        {
            _personality = value;
            OnPropertyChanged(nameof(Personality));
        }
    }

    public string Backstory
    {
        get => _backstory;
        set
        {
            _backstory = value;
            OnPropertyChanged(nameof(Backstory));
        }
    }

    public string Goals
    {
        get => _goals;
        set
        {
            _goals = value;
            OnPropertyChanged(nameof(Goals));
        }
    }

    public string Notes
    {
        get => _notes;
        set
        {
            _notes = value;
            OnPropertyChanged(nameof(Notes));
        }
    }

    // Custom fields support
    public ObservableCollection<CharacterField> CustomFields { get; set; } = new();

    // Backwards compatibility - keeping Description as an alias to Notes
    public string Description
    {
        get => _notes;
        set
        {
            _notes = value;
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(Notes));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class CharacterField : INotifyPropertyChanged
{
    private string _label = string.Empty;
    private string _value = string.Empty;

    public string Label
    {
        get => _label;
        set
        {
            _label = value;
            OnPropertyChanged(nameof(Label));
        }
    }

    public string Value
    {
        get => _value;
        set
        {
            _value = value;
            OnPropertyChanged(nameof(Value));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}


