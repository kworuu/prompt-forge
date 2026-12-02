using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

public sealed class SkillService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<List<Skill>> ListAsync(Guid workspaceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Skills.AsNoTracking().Where(s => s.WorkspaceId == workspaceId)
            .OrderBy(s => s.Title).ToListAsync();
    }

    public async Task SaveAsync(Skill s)
    {
        await using var db = await factory.CreateDbContextAsync();
        var existing = await db.Skills.FirstOrDefaultAsync(x => x.Id == s.Id);
        if (existing is null)
        {
            s.UpdatedAt = DateTime.UtcNow;
            db.Skills.Add(s);
        }
        else
        {
            existing.Title = s.Title; existing.Category = s.Category; existing.Description = s.Description;
            existing.Tags = s.Tags; existing.Markdown = s.Markdown; existing.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Deletes the skill and removes its id from every agent that referenced it (no FK on the uuid[]).</summary>
    public async Task DeleteAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var skill = await db.Skills.FirstOrDefaultAsync(s => s.Id == id);
        if (skill is null) return;
        var agents = await db.Agents.Where(a => a.WorkspaceId == skill.WorkspaceId).ToListAsync();
        foreach (var a in agents.Where(a => a.SkillIds.Contains(id)))
            a.SkillIds = a.SkillIds.Where(x => x != id).ToArray();
        db.Skills.Remove(skill);
        await db.SaveChangesAsync();
    }
}
