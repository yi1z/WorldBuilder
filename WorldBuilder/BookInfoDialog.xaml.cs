using System.Windows;
using WorldBuilder.Models;

namespace WorldBuilder;

/// <summary>
/// Dialog for editing book information
/// </summary>
public partial class BookInfoDialog : Window
{
    public string BookTitle { get; private set; } = string.Empty;
    public string BookAuthor { get; private set; } = string.Empty;
    public string BookDescription { get; private set; } = string.Empty;

    private readonly Book _book;

    public BookInfoDialog(Book book)
    {
        InitializeComponent();
        
        _book = book ?? throw new ArgumentNullException(nameof(book));
        
        // Load current values
        TitleTextBox.Text = _book.Title;
        AuthorTextBox.Text = _book.Author;
        DescriptionTextBox.Text = _book.Description;
        
        // Display metadata
        MetadataTextBlock.Text = 
            $"Created: {_book.CreatedDate:MMMM dd, yyyy 'at' hh:mm tt}\n" +
            $"Last Modified: {_book.LastModified:MMMM dd, yyyy 'at' hh:mm tt}";
        
        TitleTextBox.Focus();
        TitleTextBox.SelectAll();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // Validate title
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            MessageBox.Show(
                "Please enter a book title.",
                "Validation Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            TitleTextBox.Focus();
            return;
        }

        BookTitle = TitleTextBox.Text.Trim();
        BookAuthor = string.IsNullOrWhiteSpace(AuthorTextBox.Text) 
            ? "Unknown Author" 
            : AuthorTextBox.Text.Trim();
        BookDescription = DescriptionTextBox.Text.Trim();

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

