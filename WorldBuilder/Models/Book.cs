using System.ComponentModel;

namespace WorldBuilder.Models;

/// <summary>
/// Represents a book/project with metadata
/// </summary>
public class Book : INotifyPropertyChanged
{
    private string _id = string.Empty;
    private string _title = string.Empty;
    private string _author = string.Empty;
    private string _description = string.Empty;
    private DateTime _createdDate;
    private DateTime _lastModified;

    public string Id
    {
        get => _id;
        set
        {
            _id = value;
            OnPropertyChanged(nameof(Id));
        }
    }

    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            OnPropertyChanged(nameof(Title));
        }
    }

    public string Author
    {
        get => _author;
        set
        {
            _author = value;
            OnPropertyChanged(nameof(Author));
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value;
            OnPropertyChanged(nameof(Description));
        }
    }

    public DateTime CreatedDate
    {
        get => _createdDate;
        set
        {
            _createdDate = value;
            OnPropertyChanged(nameof(CreatedDate));
        }
    }

    public DateTime LastModified
    {
        get => _lastModified;
        set
        {
            _lastModified = value;
            OnPropertyChanged(nameof(LastModified));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public override string ToString() => Title;
}

