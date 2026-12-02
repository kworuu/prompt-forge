using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

public sealed class AgentService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<List<Agent>> ListAsync(Guid workspaceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Agents.AsNoTracking().Where(a => a.WorkspaceId == workspaceId)
            .OrderBy(a => a.Name).ToListAsync();
    }

    public async Task SaveAsync(Agent a)
    {
        await using var db = await factory.CreateDbContextAsync();
        var existing = await db.Agents.FirstOrDefaultAsync(x => x.Id == a.Id);
        if (existing is null)
        {
            a.UpdatedAt = DateTime.UtcNow;
            db.Agents.Add(a);
        }
        else
        {
            existing.Name = a.Name; existing.Role = a.Role; existing.Model = a.Model; existing.Accent = a.Accent;
            existing.CustomInstructions = a.CustomInstructions; existing.SkillIds = a.SkillIds;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Agents.Where(a => a.Id == id).ExecuteDeleteAsync();
    }
}
