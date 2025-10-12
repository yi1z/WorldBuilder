using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using WorldBuilder.Models;
using WorldBuilder.Services;

namespace WorldBuilder;

/// <summary>
/// Dashboard for managing multiple books
/// </summary>
public partial class DashboardWindow : Window
{
    private readonly ObservableCollection<Book> _books = new();
    private readonly BookManagerService _bookManager;

    public ICommand OpenBookCommand { get; }

    public DashboardWindow()
    {
        InitializeComponent();
        
        _bookManager = new BookManagerService();
        BooksItemsControl.ItemsSource = _books;

        // Setup command for opening books
        OpenBookCommand = new RelayCommand<Book>(OpenBook);
        DataContext = this;

        _ = LoadBooksAsync();
    }

    private async Task LoadBooksAsync()
    {
        try
        {
            StatusTextBlock.Text = "Loading books...";
            
            var books = await _bookManager.GetAllBooksAsync();
            _books.Clear();
            
            foreach (var book in books)
            {
                _books.Add(book);
            }

            UpdateEmptyState();
            StatusTextBlock.Text = $"Loaded {_books.Count} book(s)";
            
            await Task.Delay(2000);
            StatusTextBlock.Text = "Ready";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error loading books: {ex.Message}";
        }
    }

    private void NewBook_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new NewBookDialog
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            var newBook = new Book
            {
                Id = Guid.NewGuid().ToString(),
                Title = dialog.BookTitle,
                Author = dialog.BookAuthor,
                Description = dialog.BookDescription,
                CreatedDate = DateTime.Now,
                LastModified = DateTime.Now
            };

            _books.Add(newBook);
            _ = _bookManager.SaveBookMetadataAsync(newBook);
            
            UpdateEmptyState();
            StatusTextBlock.Text = $"Created book: {newBook.Title}";
        }
    }

    private void OpenBook(Book? book)
    {
        if (book == null) return;

        var mainWindow = new MainWindow(book);
        mainWindow.Show();
        this.Close();
    }

    private async void DeleteBook_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button || button.Tag is not Book book)
            return;

        var result = MessageBox.Show(
            $"Are you sure you want to delete '{book.Title}'?\n\nThis action cannot be undone.",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            try
            {
                await _bookManager.DeleteBookAsync(book.Id);
                _books.Remove(book);
                UpdateEmptyState();
                StatusTextBlock.Text = $"Deleted book: {book.Title}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to delete book: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }

    private void UpdateEmptyState()
    {
        EmptyStatePanel.Visibility = _books.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}

/// <summary>
/// Simple relay command implementation
/// </summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute == null || _canExecute((T?)parameter);
    }

    public void Execute(object? parameter)
    {
        _execute((T?)parameter);
    }
}

