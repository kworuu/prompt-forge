using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

/// <summary>Scoped = one per Blazor circuit (per browser tab). Holds the active workspace + sidebar counts.</summary>
public sealed class WorkspaceState(IDbContextFactory<AppDbContext> factory, AppOptions opts)
{
    public List<ProjectWorkspace> Workspaces { get; private set; } = [];
    public ProjectWorkspace? Active { get; private set; }
    public int PromptCount { get; private set; }
    public int AgentCount { get; private set; }
    public int SkillCount { get; private set; }
    public int CliCount { get; private set; }
    public bool Ready { get; private set; }
    public string AuthorName => opts.DisplayName;
    public event Action? OnChange;

    public async Task InitAsync()
    {
        if (Ready) return;
        await using var db = await factory.CreateDbContextAsync();
        Workspaces = await db.Workspaces.Where(w => w.UserId == opts.UserId).OrderBy(w => w.CreatedAt).ToListAsync();
        if (Workspaces.Count == 0)
        {
            var ws = await CreateInternalAsync(db, "My First Project");
            Workspaces.Add(ws);
        }
        Active = Workspaces[0];
        await RefreshCountsAsync();
        Ready = true;
        OnChange?.Invoke();
    }

    public async Task SelectAsync(Guid id)
    {
        Active = Workspaces.First(w => w.Id == id);
        await RefreshCountsAsync();
        OnChange?.Invoke();
    }

    public async Task CreateWorkspaceAsync(string name)
    {
        await using var db = await factory.CreateDbContextAsync();
        var ws = await CreateInternalAsync(db, name.Trim());
        Workspaces.Add(ws);
        Active = ws;
        await RefreshCountsAsync();
        OnChange?.Invoke();
    }

    public async Task RefreshCountsAsync()
    {
        if (Active is null) return;
        await using var db = await factory.CreateDbContextAsync();
        var id = Active.Id;
        PromptCount = await db.Prompts.CountAsync(p => p.WorkspaceId == id);
        AgentCount = await db.Agents.CountAsync(p => p.WorkspaceId == id);
        SkillCount = await db.Skills.CountAsync(p => p.WorkspaceId == id);
        CliCount = await db.CliConfigs.CountAsync(p => p.WorkspaceId == id);
        OnChange?.Invoke();
    }

    private async Task<ProjectWorkspace> CreateInternalAsync(AppDbContext db, string name)
    {
        var baseSlug = Regex.Replace(name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (baseSlug.Length == 0) baseSlug = "new-workspace";
        var slug = baseSlug;
        if (await db.Workspaces.AnyAsync(w => w.UserId == opts.UserId && w.Slug == slug))
            slug = $"{baseSlug}-{Guid.NewGuid().ToString("N")[..4]}";

        const string tpl = "Act as a {{role}}. Refactor this {{language}} snippet:\n\n{{code}}";
        var prompt = new Prompt
        {
            Title = "Starter Prompt Template",
            Category = "Coding",
            Tags = ["starter", "template"],
            Template = tpl,
            DefaultValues = new() { ["role"] = "Senior Software Engineer", ["language"] = "csharp", ["code"] = "int Sum(int[] a) => a.Sum();" },
            Versions = [new PromptVersion { Version = 1, Summary = "Initial draft", Author = opts.DisplayName, Template = tpl }]
        };
        var ws = new ProjectWorkspace { UserId = opts.UserId, Name = name, Slug = slug, Environment = "Local", Accent = "cyan", Prompts = [prompt] };
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }
}
