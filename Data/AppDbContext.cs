using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace PromptForge.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProjectWorkspace> Workspaces => Set<ProjectWorkspace>();
    public DbSet<Prompt> Prompts => Set<Prompt>();
    public DbSet<PromptVersion> PromptVersions => Set<PromptVersion>();
    public DbSet<Agent> Agents => Set<Agent>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<CliConfig> CliConfigs => Set<CliConfig>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<ProjectWorkspace>().ToTable("project_workspaces");
        mb.Entity<Prompt>().ToTable("prompts");
        mb.Entity<PromptVersion>().ToTable("prompt_versions");
        mb.Entity<Agent>().ToTable("agents");
        mb.Entity<Skill>().ToTable("skills");
        mb.Entity<CliConfig>().ToTable("cli_configs");

        mb.Entity<ProjectWorkspace>().HasMany(w => w.Prompts).WithOne().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProjectWorkspace>().HasMany(w => w.Agents).WithOne().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProjectWorkspace>().HasMany(w => w.Skills).WithOne().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProjectWorkspace>().HasMany(w => w.CliConfigs).WithOne().HasForeignKey(p => p.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Prompt>().HasMany(p => p.Versions).WithOne().HasForeignKey(v => v.PromptId).OnDelete(DeleteBehavior.Cascade);

        // PascalCase property -> snake_case column (UserId -> user_id), except the jsonb one
        foreach (var entity in mb.Model.GetEntityTypes())
            foreach (var prop in entity.GetProperties())
            {
                if (prop.Name == nameof(Prompt.DefaultValuesJson)) continue;
                prop.SetColumnName(Regex.Replace(prop.Name, "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant());
            }

        mb.Entity<Prompt>().Property(p => p.DefaultValuesJson).HasColumnName("default_values").HasColumnType("jsonb");
    }
}
