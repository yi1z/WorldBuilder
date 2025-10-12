using System.Windows;

namespace WorldBuilder;

public partial class AutoFormatDialog : Window
{
    public bool IndentParagraphs { get; private set; }
    public bool RemoveExtraLines { get; private set; }
    public bool FormatDialogue { get; private set; }
    public bool PreserveSceneBreaks { get; private set; }
    
    public AutoFormatDialog()
    {
        InitializeComponent();
    }
    
    private void Format_Click(object sender, RoutedEventArgs e)
    {
        // Get checkbox values
        IndentParagraphs = IndentParagraphsCheckBox.IsChecked == true;
        RemoveExtraLines = RemoveExtraLinesCheckBox.IsChecked == true;
        FormatDialogue = FormatDialogueCheckBox.IsChecked == true;
        PreserveSceneBreaks = PreserveSceneBreaksCheckBox.IsChecked == true;
        
        DialogResult = true;
        Close();
    }
    
    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

