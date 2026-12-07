using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using PromptForge.Components;
using PromptForge.Data;
using PromptForge.Services;

try { Env.TraversePath().Load(); } catch (FileNotFoundException) { /* production uses real env vars */ }

var builder = WebApplication.CreateBuilder(args);

var connStr = ToNpgsql(Env.GetString("DATABASE_URL")
    ?? throw new InvalidOperationException("DATABASE_URL missing. Copy .env.example to .env"));
var userId = Guid.Parse(Env.GetString("APP_USER_ID", "00000000-0000-0000-0000-000000000001"));
var userName = Env.GetString("APP_USER_NAME", "PromptForge User");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(connStr));
builder.Services.AddSingleton(new AppOptions(userId, userName));
builder.Services.AddScoped<WorkspaceState>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<PromptService>();
builder.Services.AddScoped<SkillService>();
builder.Services.AddScoped<AgentService>();
builder.Services.AddScoped<CliConfigService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

// Supabase gives a postgresql:// URI, Npgsql wants key=value pairs.
static string ToNpgsql(string url)
{
    if (!url.StartsWith("postgres", StringComparison.OrdinalIgnoreCase)) return url;
    var u = new Uri(url);
    var user = Uri.UnescapeDataString(u.UserInfo.Split(':')[0]);
    var pass = Uri.UnescapeDataString(u.UserInfo[(u.UserInfo.IndexOf(':') + 1)..]);
    return $"Host={u.Host};Port={(u.Port > 0 ? u.Port : 5432)};Database={u.AbsolutePath.Trim('/')};" +
           $"Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true";
}
