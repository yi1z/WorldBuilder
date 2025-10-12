using System.Windows;
using System.Windows.Threading;
using WorldBuilder.Models;
using WorldBuilder.Services;

namespace WorldBuilder;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly BookManagerService _bookManager;
    private readonly Book _currentBook;
    private readonly DispatcherTimer _autoSaveTimer;
    private bool _hasUnsavedChanges = false;
    private DateTime _lastSaveTime = DateTime.MinValue;

    public MainWindow(Book book)
    {
        InitializeComponent();
        
        _currentBook = book ?? throw new ArgumentNullException(nameof(book));
        _bookManager = new BookManagerService();
        
        // Update window title with book name
        Title = $"WorldBuilder - {_currentBook.Title}";
        
        // Setup autosave timer (every 30 seconds)
        _autoSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _autoSaveTimer.Tick += AutoSaveTimer_Tick;
        _autoSaveTimer.Start();

        // Subscribe to data changed events from tabs
        MainWritingTab.DataChanged += Tab_DataChanged;
        CharactersTab.DataChanged += Tab_DataChanged;
        PlotOutlineTab.DataChanged += Tab_DataChanged;
        SettingsTab.DataChanged += Tab_DataChanged;

        _ = LoadDataAsync(); // Load saved data on startup
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        
        // Save before closing
        if (_hasUnsavedChanges)
        {
            _ = SaveDataAsync();
        }
        
        _autoSaveTimer.Stop();
    }

    private void Tab_DataChanged(object? sender, EventArgs e)
    {
        MarkAsChanged();
    }

    #region Autosave Methods

    private async void AutoSaveTimer_Tick(object? sender, EventArgs e)
    {
        if (_hasUnsavedChanges)
        {
            await SaveDataAsync();
        }
    }

    private async Task SaveDataAsync()
    {
        try
        {
            StatusTextBlock.Text = "Saving...";

            var projectData = new ProjectData
            {
                Volumes = MainWritingTab.GetVolumes(),
                Characters = CharactersTab.GetCharacters(),
                PlotPoints = PlotOutlineTab.GetPlotPoints(),
                Settings = SettingsTab.GetSettings()
            };

            bool success = await _bookManager.SaveBookDataAsync(_currentBook.Id, projectData);

            if (success)
            {
                // Update book's last modified time
                _currentBook.LastModified = DateTime.Now;
                await _bookManager.SaveBookMetadataAsync(_currentBook);

                _hasUnsavedChanges = false;
                _lastSaveTime = DateTime.Now;
                StatusTextBlock.Text = "Saved successfully";
                LastSavedTextBlock.Text = $"Last saved: {_lastSaveTime:HH:mm:ss}";
                
                // Clear status message after 3 seconds
                await Task.Delay(3000);
                if (StatusTextBlock.Text == "Saved successfully")
                {
                    StatusTextBlock.Text = "Ready";
                }
            }
            else
            {
                StatusTextBlock.Text = "Save failed";
            }
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error saving: {ex.Message}";
        }
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var projectData = await _bookManager.LoadBookDataAsync(_currentBook.Id);

            if (projectData != null)
            {
                // Load data into tabs
                MainWritingTab.LoadVolumes(projectData.Volumes);
                CharactersTab.LoadCharacters(projectData.Characters);
                PlotOutlineTab.LoadPlotPoints(projectData.PlotPoints);
                SettingsTab.LoadSettings(projectData.Settings);

                _lastSaveTime = projectData.LastSaved;
                LastSavedTextBlock.Text = $"Last saved: {_lastSaveTime:HH:mm:ss}";
                StatusTextBlock.Text = "Book loaded";
                
                await Task.Delay(2000);
                StatusTextBlock.Text = "Ready";
            }
            else
            {
                StatusTextBlock.Text = "Ready - New Book";
            }
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Error loading: {ex.Message}";
        }
    }

    private void MarkAsChanged()
    {
        _hasUnsavedChanges = true;
    }

    #endregion

    #region Menu Handlers

    private void BookInfo_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new BookInfoDialog(_currentBook)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            // Update the book metadata
            _currentBook.Title = dialog.BookTitle;
            _currentBook.Author = dialog.BookAuthor;
            _currentBook.Description = dialog.BookDescription;
            _currentBook.LastModified = DateTime.Now;

            // Save metadata
            _ = _bookManager.SaveBookMetadataAsync(_currentBook);

            // Update window title
            Title = $"WorldBuilder - {_currentBook.Title}";
            StatusTextBlock.Text = "Book info updated";
        }
    }

    private async void BackToDashboard_Click(object sender, RoutedEventArgs e)
    {
        // Save any unsaved changes
        if (_hasUnsavedChanges)
        {
            await SaveDataAsync();
        }

        // Open dashboard
        var dashboard = new DashboardWindow();
        dashboard.Show();
        
        // Close this window
        this.Close();
    }

    #endregion
}