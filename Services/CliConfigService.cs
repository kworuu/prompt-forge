using Microsoft.EntityFrameworkCore;
using PromptForge.Data;

namespace PromptForge.Services;

public sealed class CliConfigService(IDbContextFactory<AppDbContext> factory)
{
    public async Task<List<CliConfig>> ListAsync(Guid workspaceId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.CliConfigs.AsNoTracking().Where(c => c.WorkspaceId == workspaceId)
            .OrderBy(c => c.Tool).ThenBy(c => c.Title).ToListAsync();
    }

    public async Task SaveAsync(CliConfig c)
    {
        await using var db = await factory.CreateDbContextAsync();
        var existing = await db.CliConfigs.FirstOrDefaultAsync(x => x.Id == c.Id);
        if (existing is null)
        {
            c.UpdatedAt = DateTime.UtcNow;
            db.CliConfigs.Add(c);
        }
        else
        {
            existing.Tool = c.Tool; existing.Title = c.Title; existing.Filename = c.Filename;
            existing.Format = c.Format; existing.Description = c.Description; existing.Content = c.Content;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.CliConfigs.Where(c => c.Id == id).ExecuteDeleteAsync();
    }
}
