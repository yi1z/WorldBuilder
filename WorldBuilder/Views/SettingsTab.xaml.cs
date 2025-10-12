using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WorldBuilder.Models;

namespace WorldBuilder.Views;

/// <summary>
/// Settings Tab for managing locations and settings
/// </summary>
public partial class SettingsTab : UserControl
{
    private readonly ObservableCollection<Setting> _settings = new();
    private bool _isUpdatingSetting = false;

    public event EventHandler? DataChanged;
    public event EventHandler? NavigateToTab;
    public event EventHandler? NavigateToDashboard;
    public event EventHandler? ShowBookInfo;

    public SettingsTab()
    {
        InitializeComponent();
        SettingListBox.ItemsSource = _settings;
        
        // Wire up navigation bar events
        NavigationBar.SetActiveTab(3); // Settings tab
        NavigationBar.NavigateToTab += (s, e) => NavigateToTab?.Invoke(s, e);
        NavigationBar.NavigateToDashboard += (s, e) => NavigateToDashboard?.Invoke(s, e);
        NavigationBar.ShowBookInfo += (s, e) => ShowBookInfo?.Invoke(s, e);
    }

    public void LoadSettings(List<Setting> settings)
    {
        _settings.Clear();
        foreach (var setting in settings)
        {
            _settings.Add(setting);
        }
    }

    public List<Setting> GetSettings()
    {
        return _settings.ToList();
    }

    #region Setting Methods

    private void AddSetting_Click(object sender, RoutedEventArgs e)
    {
        var newSetting = new Setting { Name = "New Location" };
        _settings.Add(newSetting);
        SettingListBox.SelectedItem = newSetting;
        OnDataChanged();
    }

    private void DeleteSetting_Click(object sender, RoutedEventArgs e)
    {
        if (SettingListBox.SelectedItem is Setting setting)
        {
            _settings.Remove(setting);
            SettingNameTextBox.Clear();
            SettingDescriptionTextBox.Clear();
            OnDataChanged();
        }
    }

    private void SettingListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SettingListBox.SelectedItem is Setting setting)
        {
            _isUpdatingSetting = true;
            SettingNameTextBox.Text = setting.Name;
            SettingDescriptionTextBox.Text = setting.Description;
            _isUpdatingSetting = false;
        }
        else
        {
            SettingNameTextBox.Clear();
            SettingDescriptionTextBox.Clear();
        }
    }

    private void SettingName_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingSetting && SettingListBox.SelectedItem is Setting setting)
        {
            setting.Name = SettingNameTextBox.Text;
            OnDataChanged();
        }
    }

    private void SettingDescription_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isUpdatingSetting && SettingListBox.SelectedItem is Setting setting)
        {
            setting.Description = SettingDescriptionTextBox.Text;
            OnDataChanged();
        }
    }

    #endregion

    private void OnDataChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}

