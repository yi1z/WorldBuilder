using System.Collections.ObjectModel;
using System.ComponentModel;

namespace WorldBuilder.Models;

/// <summary>
/// Represents a folder that can contain characters and subfolders
/// </summary>
public class CharacterFolder : INotifyPropertyChanged
{
    private string _name = string.Empty;

    public CharacterFolder()
    {
        Subfolders = new ObservableCollection<CharacterFolder>();
        Characters = new ObservableCollection<Character>();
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

    public ObservableCollection<CharacterFolder> Subfolders { get; set; }
    public ObservableCollection<Character> Characters { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Gets all characters in this folder and all subfolders recursively
    /// </summary>
    public List<Character> GetAllCharacters()
    {
        var allCharacters = new List<Character>();
        allCharacters.AddRange(Characters);
        
        foreach (var subfolder in Subfolders)
        {
            allCharacters.AddRange(subfolder.GetAllCharacters());
        }
        
        return allCharacters;
    }

    /// <summary>
    /// Gets all folders (this and all subfolders recursively)
    /// </summary>
    public List<CharacterFolder> GetAllFolders()
    {
        var allFolders = new List<CharacterFolder> { this };
        
        foreach (var subfolder in Subfolders)
        {
            allFolders.AddRange(subfolder.GetAllFolders());
        }
        
        return allFolders;
    }
}

