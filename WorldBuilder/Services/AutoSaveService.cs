using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using WorldBuilder.Models;

namespace WorldBuilder.Services;

/// <summary>
/// Service for handling autosave and load operations
/// </summary>
public class AutoSaveService
{
    private readonly string _saveDirectory;
    private readonly string _saveFilePath;
    private readonly JsonSerializerOptions _jsonOptions;

    public AutoSaveService()
    {
        // Save in AppData/Local/WorldBuilder
        _saveDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WorldBuilder");
        
        _saveFilePath = Path.Combine(_saveDirectory, "autosave.json");

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        // Ensure directory exists
        Directory.CreateDirectory(_saveDirectory);
    }

    /// <summary>
    /// Saves project data to the local autosave file
    /// </summary>
    public async Task<bool> SaveAsync(ProjectData projectData)
    {
        try
        {
            projectData.LastSaved = DateTime.Now;
            string json = JsonSerializer.Serialize(projectData, _jsonOptions);
            await File.WriteAllTextAsync(_saveFilePath, json);
            return true;
        }
        catch (Exception ex)
        {
            // Log error (in a real app, you'd use a logging framework)
            System.Diagnostics.Debug.WriteLine($"Error saving: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads project data from the local autosave file
    /// </summary>
    public async Task<ProjectData?> LoadAsync()
    {
        try
        {
            if (!File.Exists(_saveFilePath))
            {
                return null;
            }

            string json = await File.ReadAllTextAsync(_saveFilePath);
            var projectData = JsonSerializer.Deserialize<ProjectData>(json, _jsonOptions);
            return projectData;
        }
        catch (Exception ex)
        {
            // Log error
            System.Diagnostics.Debug.WriteLine($"Error loading: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Checks if an autosave file exists
    /// </summary>
    public bool AutoSaveExists()
    {
        return File.Exists(_saveFilePath);
    }

    /// <summary>
    /// Gets the path to the autosave file
    /// </summary>
    public string GetSaveFilePath()
    {
        return _saveFilePath;
    }

    /// <summary>
    /// Creates a backup of the current autosave file
    /// </summary>
    public void CreateBackup()
    {
        try
        {
            if (File.Exists(_saveFilePath))
            {
                string backupPath = Path.Combine(_saveDirectory, 
                    $"autosave_backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                File.Copy(_saveFilePath, backupPath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error creating backup: {ex.Message}");
        }
    }
}

