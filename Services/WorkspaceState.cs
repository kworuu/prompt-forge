using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

/// <summary>Scoped = one per Blazor circuit (per browser tab). Holds the signed-in user, active workspace and sidebar counts.</summary>
public sealed class WorkspaceState(IDbContextFactory<AppDbContext> factory, AuthenticationStateProvider auth)
{
    private Guid _userId;

    public List<ProjectWorkspace> Workspaces { get; private set; } = [];
    public ProjectWorkspace? Active { get; private set; }
    public int PromptCount { get; private set; }
    public int AgentCount { get; private set; }
    public int SkillCount { get; private set; }
    public int CliCount { get; private set; }
    public bool Ready { get; private set; }
    public string AuthorName { get; private set; } = string.Empty;
    public event Action? OnChange;

    /// <returns>false when nobody is signed in (caller should redirect to /login).</returns>
    public async Task<bool> InitAsync()
    {
        if (Ready) return true;

        var user = (await auth.GetAuthenticationStateAsync()).User;
        if (user.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out _userId))
            return false;
        AuthorName = user.Identity.Name ?? user.FindFirst(ClaimTypes.Email)?.Value ?? "User";

        await using var db = await factory.CreateDbContextAsync();
        Workspaces = await db.Workspaces.Where(w => w.UserId == _userId).OrderBy(w => w.CreatedAt).ToListAsync();
        if (Workspaces.Count == 0)
        {
            var ws = await CreateInternalAsync(db, "My First Project");
            Workspaces.Add(ws);
        }
        Active = Workspaces[0];
        await RefreshCountsAsync();
        Ready = true;
        OnChange?.Invoke();
        return true;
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
        if (await db.Workspaces.AnyAsync(w => w.UserId == _userId && w.Slug == slug))
            slug = $"{baseSlug}-{Guid.NewGuid().ToString("N")[..4]}";

        const string tpl = "Act as a {{role}}. Refactor this {{language}} snippet:\n\n{{code}}";
        var prompt = new Prompt
        {
            Title = "Starter Prompt Template",
            Category = "Coding",
            Tags = ["starter", "template"],
            Template = tpl,
            DefaultValues = new() { ["role"] = "Senior Software Engineer", ["language"] = "csharp", ["code"] = "int Sum(int[] a) => a.Sum();" },
            Versions = [new PromptVersion { Version = 1, Summary = "Initial draft", Author = AuthorName, Template = tpl }]
        };
        var ws = new ProjectWorkspace { UserId = _userId, Name = name, Slug = slug, Environment = "Local", Accent = "cyan", Prompts = [prompt] };
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }
}
