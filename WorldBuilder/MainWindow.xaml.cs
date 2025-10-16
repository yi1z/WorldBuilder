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
    private bool _isNavigating = false;

    public MainWindow(Book? book = null)
    {
        InitializeComponent();
        
        // Handle null book gracefully by creating a default book
        if (book == null)
        {
            _currentBook = new Book
            {
                Id = Guid.NewGuid().ToString(),
                Title = "Untitled Book",
                Author = "Unknown Author",
                Description = "New book created",
                CreatedDate = DateTime.Now,
                LastModified = DateTime.Now
            };
        }
        else
        {
            _currentBook = book;
        }
        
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

        // Subscribe to navigation events from all tabs
        MainWritingTab.NavigateToTab += Tab_NavigateToTab;
        MainWritingTab.NavigateToDashboard += Tab_NavigateToDashboard;
        MainWritingTab.ShowBookInfo += Tab_ShowBookInfo;
        
        CharactersTab.NavigateToTab += Tab_NavigateToTab;
        CharactersTab.NavigateToDashboard += Tab_NavigateToDashboard;
        CharactersTab.ShowBookInfo += Tab_ShowBookInfo;
        
        PlotOutlineTab.NavigateToTab += Tab_NavigateToTab;
        PlotOutlineTab.NavigateToDashboard += Tab_NavigateToDashboard;
        PlotOutlineTab.ShowBookInfo += Tab_ShowBookInfo;
        
        SettingsTab.NavigateToTab += Tab_NavigateToTab;
        SettingsTab.NavigateToDashboard += Tab_NavigateToDashboard;
        SettingsTab.ShowBookInfo += Tab_ShowBookInfo;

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
            MainWritingTab.UpdateStatus("Saving...");

            var projectData = new ProjectData
            {
                Volumes = MainWritingTab.GetVolumes(),
                Characters = CharactersTab.GetCharacters(),
                CharacterFolders = CharactersTab.GetFolders(),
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
                MainWritingTab.UpdateStatus("Saved successfully");
                MainWritingTab.UpdateLastSaved(_lastSaveTime);
                
                // Clear status message after 3 seconds
                await Task.Delay(3000);
                MainWritingTab.UpdateStatus("Ready");
            }
            else
            {
                MainWritingTab.UpdateStatus("Save failed");
            }
        }
        catch (Exception ex)
        {
            MainWritingTab.UpdateStatus($"Error saving: {ex.Message}");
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
                if (projectData.CharacterFolders != null)
                {
                    CharactersTab.LoadFolders(projectData.CharacterFolders);
                }
                PlotOutlineTab.LoadPlotPoints(projectData.PlotPoints);
                SettingsTab.LoadSettings(projectData.Settings);

                _lastSaveTime = projectData.LastSaved;
                MainWritingTab.UpdateLastSaved(_lastSaveTime);
                MainWritingTab.UpdateStatus("Book loaded");
                
                await Task.Delay(2000);
                MainWritingTab.UpdateStatus("Ready");
            }
            else
            {
                MainWritingTab.UpdateStatus("Ready - New Book");
            }
        }
        catch (Exception ex)
        {
            MainWritingTab.UpdateStatus($"Error loading: {ex.Message}");
        }
    }

    private void MarkAsChanged()
    {
        _hasUnsavedChanges = true;
    }

    #endregion

    #region Navigation Handlers

    private void Tab_NavigateToTab(object? sender, EventArgs e)
    {
        if (e is Views.TabNavigationEventArgs args)
        {
            // Navigate to the specified tab
            var grid = Content as System.Windows.Controls.Grid;
            if (grid != null && grid.Children.Count > 1)
            {
                var tabControl = grid.Children[1] as System.Windows.Controls.TabControl;
                if (tabControl != null && args.TabIndex >= 0 && args.TabIndex < tabControl.Items.Count)
                {
                    tabControl.SelectedIndex = args.TabIndex;
                }
            }
        }
    }

    private async void Tab_NavigateToDashboard(object? sender, EventArgs e)
    {
        await BackToDashboard();
    }

    private void Tab_ShowBookInfo(object? sender, EventArgs e)
    {
        BookInfo_Click(this, new RoutedEventArgs());
    }

    private async Task BackToDashboard()
    {
        // Prevent multiple navigation attempts
        if (_isNavigating)
        {
            return;
        }

        _isNavigating = true;

        try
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
        catch
        {
            // Reset flag if navigation fails
            _isNavigating = false;
            throw;
        }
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
            MainWritingTab.UpdateStatus("Book info updated");
        }
    }

    private async void BackToDashboard_Click(object sender, RoutedEventArgs e)
    {
        await BackToDashboard();
    }

    #endregion
}