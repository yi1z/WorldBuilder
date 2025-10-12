using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Reusable control for managing custom character fields
/// </summary>
public partial class CustomFieldsSection : UserControl
{
    public static readonly DependencyProperty FieldsProperty =
        DependencyProperty.Register(nameof(Fields), typeof(ObservableCollection<CharacterField>), 
            typeof(CustomFieldsSection),
            new PropertyMetadata(null, OnFieldsChanged));

    public ObservableCollection<CharacterField>? Fields
    {
        get => (ObservableCollection<CharacterField>?)GetValue(FieldsProperty);
        set => SetValue(FieldsProperty, value);
    }

    public event RoutedEventHandler? AddFieldRequested;
    public event RoutedEventHandler? DeleteFieldRequested;

    public CustomFieldsSection()
    {
        InitializeComponent();
    }

    private static void OnFieldsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CustomFieldsSection control)
        {
            control.FieldsItemsControl.ItemsSource = e.NewValue as System.Collections.IEnumerable;
            control.UpdateVisibility();
        }
    }

    private void AddField_Click(object sender, RoutedEventArgs e)
    {
        AddFieldRequested?.Invoke(this, e);
    }

    private void DeleteField_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is CharacterField field)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete the field '{field.Label}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                DeleteFieldRequested?.Invoke(field, e);
            }
        }
    }

    public void UpdateVisibility()
    {
        if (Fields != null)
        {
            NoFieldsText.Visibility = Fields.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}

