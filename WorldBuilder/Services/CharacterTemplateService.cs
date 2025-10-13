using System.Collections.Generic;
using System.Linq;
using WorldBuilder.Models;

namespace WorldBuilder.Services;

public class CharacterTemplateService
{
    private readonly List<CharacterTemplate> _templates = new();

    public CharacterTemplateService()
    {
        InitializeDefaultTemplates();
    }

    private void InitializeDefaultTemplates()
    {
        // Basic Character Template
        var basicTemplate = new CharacterTemplate("Basic Character", "A comprehensive character template with all essential fields")
        {
            Entries = new List<TemplateEntry>
            {
                new("Role", "", false),
                new("Age", "", false),
                new("Physical Appearance", ""),
                new("Personality", ""),
                new("Background", ""),
                new("Goals & Motivations", ""),
                new("Relationships", ""),
                new("Skills & Abilities", ""),
                new("Weaknesses", ""),
                new("Additional Notes", "")
            }
        };

        // Minimal Character Template
        var minimalTemplate = new CharacterTemplate("Minimal Character", "A simple template with just the basics")
        {
            Entries = new List<TemplateEntry>
            {
                new("Role", "", false),
                new("Age", "", false),
                new("Description", ""),
                new("Notes", "")
            }
        };

        // Fantasy Character Template
        var fantasyTemplate = new CharacterTemplate("Fantasy Character", "A template designed for fantasy characters")
        {
            Entries = new List<TemplateEntry>
            {
                new("Race/Species", "", false),
                new("Class/Occupation", "", false),
                new("Age", "", false),
                new("Physical Appearance", ""),
                new("Personality", ""),
                new("Background", ""),
                new("Magic/Abilities", ""),
                new("Equipment", ""),
                new("Goals & Motivations", ""),
                new("Relationships", ""),
                new("Weaknesses", ""),
                new("Additional Notes", "")
            }
        };

        // Modern Character Template
        var modernTemplate = new CharacterTemplate("Modern Character", "A template designed for contemporary characters")
        {
            Entries = new List<TemplateEntry>
            {
                new("Occupation", "", false),
                new("Age", "", false),
                new("Physical Appearance", ""),
                new("Personality", ""),
                new("Background", ""),
                new("Education", ""),
                new("Skills & Talents", ""),
                new("Goals & Aspirations", ""),
                new("Relationships", ""),
                new("Hobbies & Interests", ""),
                new("Additional Notes", "")
            }
        };

        // Villain Template
        var villainTemplate = new CharacterTemplate("Villain", "A template designed for antagonists")
        {
            Entries = new List<TemplateEntry>
            {
                new("Role", "", false),
                new("Age", "", false),
                new("Physical Appearance", ""),
                new("Personality", ""),
                new("Background", ""),
                new("Motivations & Goals", ""),
                new("Methods & Tactics", ""),
                new("Resources & Allies", ""),
                new("Weaknesses", ""),
                new("Relationship to Protagonist", ""),
                new("Additional Notes", "")
            }
        };

        _templates.Add(basicTemplate);
        _templates.Add(minimalTemplate);
        _templates.Add(fantasyTemplate);
        _templates.Add(modernTemplate);
        _templates.Add(villainTemplate);
    }

    public List<CharacterTemplate> GetAllTemplates()
    {
        return _templates.ToList();
    }

    public CharacterTemplate? GetTemplateByName(string name)
    {
        return _templates.FirstOrDefault(t => t.Name == name);
    }

    public void AddTemplate(CharacterTemplate template)
    {
        _templates.Add(template);
    }

    public void RemoveTemplate(CharacterTemplate template)
    {
        _templates.Remove(template);
    }
}

