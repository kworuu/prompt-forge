using System.Security.Claims;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using PromptForge.Components;
using PromptForge.Data;
using PromptForge.Services;

try { Env.TraversePath().Load(); } catch (FileNotFoundException) { /* production uses real env vars */ }

var builder = WebApplication.CreateBuilder(args);

var connStr = ToNpgsql(Env.GetString("DATABASE_URL")
    ?? throw new InvalidOperationException("DATABASE_URL missing. Copy .env.example to .env"));
var supabaseUrl = Env.GetString("SUPABASE_URL")
    ?? throw new InvalidOperationException("SUPABASE_URL missing.");
var supabaseKey = Env.GetString("SUPABASE_PUBLISHABLE_KEY")
    ?? throw new InvalidOperationException("SUPABASE_PUBLISHABLE_KEY missing.");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(connStr));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.Cookie.Name = "promptforge.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddHttpClient<SupabaseAuthClient>(c =>
{
    c.BaseAddress = new Uri(supabaseUrl.TrimEnd('/') + "/");
    c.DefaultRequestHeaders.Add("apikey", supabaseKey);
});

builder.Services.AddScoped<WorkspaceState>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<PromptService>();
builder.Services.AddScoped<SkillService>();
builder.Services.AddScoped<AgentService>();
builder.Services.AddScoped<CliConfigService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// ---- auth endpoints (plain HTML form posts, because cookies can't be set from inside a Blazor circuit) ----
app.MapPost("/auth/login", async (HttpContext ctx, SupabaseAuthClient auth) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var email = form["email"].ToString().Trim();
    var password = form["password"].ToString();
    if (email.Length == 0 || password.Length == 0)
        return Results.Redirect("/login?error=" + Uri.EscapeDataString("Enter your email and password."));

    var r = await auth.SignInAsync(email, password);
    if (!r.Ok) return Results.Redirect("/login?error=" + Uri.EscapeDataString(r.Error ?? "Login failed."));
    await SignInCookie(ctx, r);
    return Results.Redirect("/");
}).DisableAntiforgery();

app.MapPost("/auth/register", async (HttpContext ctx, SupabaseAuthClient auth) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var name = form["name"].ToString().Trim();
    var email = form["email"].ToString().Trim();
    var password = form["password"].ToString();
    var confirm = form["confirm"].ToString();

    static IResult Fail(string msg) => Results.Redirect("/register?error=" + Uri.EscapeDataString(msg));
    if (name.Length == 0 || email.Length == 0) return Fail("Name and email are required.");
    if (password.Length < 6) return Fail("Password must be at least 6 characters.");
    if (password != confirm) return Fail("Passwords do not match.");

    var r = await auth.SignUpAsync(email, password, name);
    if (!r.Ok) return Fail(r.Error ?? "Sign-up failed.");
    await SignInCookie(ctx, r);
    return Results.Redirect("/");
}).DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).DisableAntiforgery();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

static Task SignInCookie(HttpContext ctx, AuthResult r)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, r.UserId.ToString()),
        new Claim(ClaimTypes.Name, r.DisplayName),
        new Claim(ClaimTypes.Email, r.Email),
    };
    var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    return ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
        new AuthenticationProperties { IsPersistent = true });
}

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
