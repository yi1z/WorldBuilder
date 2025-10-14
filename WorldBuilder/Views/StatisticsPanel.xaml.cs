using System;
using System.Windows.Controls;

namespace WorldBuilder.Views;

public partial class StatisticsPanel : UserControl
{
    public StatisticsPanel()
    {
        InitializeComponent();
    }

    public void UpdateStatistics(int wordCount, int charCount, double readingMinutes)
    {
        WordCountText.Text = $"{wordCount:N0} word{(wordCount != 1 ? "s" : "")}";
        CharCountText.Text = $"{charCount:N0} char{(charCount != 1 ? "s" : "")}";
        ReadingTimeText.Text = $"{readingMinutes} min read";
    }

    public void UpdateAutoSaveStatus(bool isEnabled)
    {
        AutoSaveStatusText.Text = $"Autosave: {(isEnabled ? "On" : "Off")}";
    }

    public void UpdateLastSaved(DateTime lastSaved)
    {
        LastSavedText.Text = $"Last saved: {lastSaved:HH:mm:ss}";
    }
}

