using System.Windows;

namespace WorldBuilder;

/// <summary>
/// Dialog for creating a new book
/// </summary>
public partial class NewBookDialog : Window
{
    public string BookTitle { get; private set; } = string.Empty;
    public string BookAuthor { get; private set; } = string.Empty;
    public string BookDescription { get; private set; } = string.Empty;

    public NewBookDialog()
    {
        InitializeComponent();
        TitleTextBox.Focus();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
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

