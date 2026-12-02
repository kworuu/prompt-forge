using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace PromptForge.Data;

public class ProjectWorkspace
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Environment { get; set; } = "Production";
    public string Accent { get; set; } = "emerald";   // emerald | indigo | cyan
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Prompt> Prompts { get; set; } = [];
    public List<Agent> Agents { get; set; } = [];
    public List<Skill> Skills { get; set; } = [];
    public List<CliConfig> CliConfigs { get; set; } = [];
}

public class Prompt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "Coding";  // Coding | System | Data | Writing
    public string[] Tags { get; set; } = [];
    public int CurrentVersion { get; set; } = 1;
    public string Template { get; set; } = "";
    public string DefaultValuesJson { get; set; } = "{}"; // jsonb column "default_values"
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<PromptVersion> Versions { get; set; } = [];

    [NotMapped]
    public Dictionary<string, string> DefaultValues
    {
        get => JsonSerializer.Deserialize<Dictionary<string, string>>(DefaultValuesJson) ?? new();
        set => DefaultValuesJson = JsonSerializer.Serialize(value);
    }
}

public class PromptVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PromptId { get; set; }
    public int Version { get; set; }
    public string Summary { get; set; } = "";
    public string Author { get; set; } = "";
    public string Template { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Agent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-4-6";
    public string Accent { get; set; } = "indigo";    // emerald | indigo | cyan | amber
    public string CustomInstructions { get; set; } = "";
    public Guid[] SkillIds { get; set; } = [];
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Skill
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "General";
    public string Description { get; set; } = "";
    public string[] Tags { get; set; } = [];
    public string Markdown { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class CliConfig
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public string Tool { get; set; } = "Claude Code";  // Claude Code | Gemini CLI | Cursor | Other
    public string Title { get; set; } = "";
    public string Filename { get; set; } = "";
    public string Format { get; set; } = "JSON";       // JSON | YAML | MD
    public string Description { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
