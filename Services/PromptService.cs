using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

public sealed class PromptService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<List<Prompt>> ListAsync(Guid workspaceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Prompts.AsNoTracking().Where(p => p.WorkspaceId == workspaceId)
            .OrderByDescending(p => p.UpdatedAt).ToListAsync();
    }

    public async Task<List<PromptVersion>> VersionsAsync(Guid promptId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.PromptVersions.AsNoTracking().Where(v => v.PromptId == promptId)
            .OrderByDescending(v => v.Version).ToListAsync();
    }

    public async Task<Prompt> CreateAsync(Guid workspaceId, string author)
    {
        const string tpl = "Write something useful about {{topic}}.";
        await using var db = await factory.CreateDbContextAsync();
        var p = new Prompt
        {
            WorkspaceId = workspaceId, Title = "Untitled prompt", Template = tpl,
            DefaultValues = new() { ["topic"] = "" },
            Versions = [new PromptVersion { Version = 1, Summary = "Initial draft", Author = author, Template = tpl }]
        };
        db.Prompts.Add(p);
        await db.SaveChangesAsync();
        return p;
    }

    /// <summary>Saves edits. A changed template bumps the version and writes a snapshot.</summary>
    public async Task<Prompt> SaveAsync(Guid id, string title, string category, string[] tags,
        string template, Dictionary<string, string> defaults, string summary, string author)
    {
        await using var db = await factory.CreateDbContextAsync();
        var p = await db.Prompts.FirstAsync(x => x.Id == id);
        p.Title = title; p.Category = category; p.Tags = tags; p.DefaultValues = defaults;
        p.UpdatedAt = DateTime.UtcNow;
        if (p.Template != template)
        {
            p.CurrentVersion++;
            p.Template = template;
            db.PromptVersions.Add(new PromptVersion
            {
                PromptId = p.Id, Version = p.CurrentVersion, Author = author, Template = template,
                Summary = string.IsNullOrWhiteSpace(summary) ? "Updated template" : summary.Trim()
            });
        }
        await db.SaveChangesAsync();
        return p;
    }

    public async Task<Prompt> RollbackAsync(Guid id, int version, string author)
    {
        await using var db = await factory.CreateDbContextAsync();
        var old = await db.PromptVersions.FirstAsync(v => v.PromptId == id && v.Version == version);
        var p = await db.Prompts.FirstAsync(x => x.Id == id);
        p.CurrentVersion++;
        p.Template = old.Template;
        p.UpdatedAt = DateTime.UtcNow;
        db.PromptVersions.Add(new PromptVersion
        {
            PromptId = id, Version = p.CurrentVersion, Author = author, Template = old.Template,
            Summary = $"Rollback to v{version}"
        });
        await db.SaveChangesAsync();
        return p;
    }

    public async Task DeleteAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Prompts.Where(p => p.Id == id).ExecuteDeleteAsync();
    }
}
