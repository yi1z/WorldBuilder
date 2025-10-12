using System.Windows;
using System.Windows.Input;

namespace WorldBuilder;

public partial class TextInputDialog : Window
{
    public string InputText { get; private set; } = string.Empty;

    public TextInputDialog(string title, string label, string defaultValue = "")
    {
        InitializeComponent();
        
        DialogTitle.Text = title;
        DialogLabel.Text = label;
        InputTextBox.Text = defaultValue;
        
        Loaded += (s, e) =>
        {
            InputTextBox.Focus();
            InputTextBox.SelectAll();
        };
    }

    private void OK_Click(object sender, RoutedEventArgs e)
    {
        InputText = InputTextBox.Text;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OK_Click(sender, e);
        }
        else if (e.Key == Key.Escape)
        {
            Cancel_Click(sender, e);
        }
    }
}



