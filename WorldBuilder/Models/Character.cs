using System.Collections.ObjectModel;
using System.ComponentModel;

namespace WorldBuilder.Models;

public class Character : INotifyPropertyChanged
{
    private string _name = string.Empty;

    public Character()
    {
        Entries = new ObservableCollection<CharacterEntry>();
    }

    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnPropertyChanged(nameof(Name));
        }
    }

    public ObservableCollection<CharacterEntry> Entries { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class CharacterEntry : INotifyPropertyChanged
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


