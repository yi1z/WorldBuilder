using System.Collections.ObjectModel;

namespace WorldBuilder.Models;

/// <summary>
/// Represents all the data for a WorldBuilder project
/// </summary>
public class ProjectData
{
    public List<Volume> Volumes { get; set; } = new();
    public List<Character> Characters { get; set; } = new();
    public List<CharacterFolder> CharacterFolders { get; set; } = new();
    public List<PlotPoint> PlotPoints { get; set; } = new();
    public List<Setting> Settings { get; set; } = new();
    public DateTime LastSaved { get; set; }
    public string Version { get; set; } = "1.0";
}

