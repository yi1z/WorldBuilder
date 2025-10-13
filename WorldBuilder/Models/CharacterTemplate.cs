using System.Collections.Generic;

namespace WorldBuilder.Models;

public class CharacterTemplate
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<TemplateEntry> Entries { get; set; } = new();

    public CharacterTemplate()
    {
    }

    public CharacterTemplate(string name, string description)
    {
        Name = name;
        Description = description;
    }

    public Character ApplyTo(Character character)
    {
        character.Entries.Clear();
        foreach (var entry in Entries)
        {
            character.Entries.Add(new CharacterEntry
            {
                Label = entry.Label,
                Value = entry.DefaultValue
            });
        }
        return character;
    }
}

public class TemplateEntry
{
    public string Label { get; set; } = string.Empty;
    public string DefaultValue { get; set; } = string.Empty;
    public bool IsMultiLine { get; set; } = true;

    public TemplateEntry()
    {
    }

    public TemplateEntry(string label, string defaultValue = "", bool isMultiLine = true)
    {
        Label = label;
        DefaultValue = defaultValue;
        IsMultiLine = isMultiLine;
    }
}

