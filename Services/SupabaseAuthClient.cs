using System.Net.Http.Json;
using System.Text.Json;

namespace PromptForge.Services;

public sealed record AuthResult(bool Ok, string? Error = null, Guid UserId = default, string Email = "", string DisplayName = "");

/// <summary>Thin wrapper over Supabase Auth (GoTrue) REST: email + password sign-in and sign-up.</summary>
public sealed class SupabaseAuthClient(HttpClient http)
{
    public Task<AuthResult> SignInAsync(string email, string password) =>
        SendAsync("auth/v1/token?grant_type=password", new { email, password });

    public Task<AuthResult> SignUpAsync(string email, string password, string displayName) =>
        SendAsync("auth/v1/signup", new { email, password, data = new { display_name = displayName } });

    private async Task<AuthResult> SendAsync(string path, object body)
    {
        try
        {
            using var resp = await http.PostAsJsonAsync(path, body);
            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!resp.IsSuccessStatusCode)
                return new(false, ErrorText(root));

            // With "Confirm email" ON, sign-up returns the user but no session.
            if (!root.TryGetProperty("access_token", out _))
                return new(false, "Check your inbox to confirm your email, then sign in.");

            var user = root.GetProperty("user");
            var id = Guid.Parse(user.GetProperty("id").GetString()!);
            var email = user.TryGetProperty("email", out var e) ? e.GetString() ?? string.Empty : string.Empty;
            string? name = null;
            if (user.TryGetProperty("user_metadata", out var md) && md.ValueKind == JsonValueKind.Object &&
                md.TryGetProperty("display_name", out var dn))
                name = dn.GetString();
            if (string.IsNullOrWhiteSpace(name))
                name = email.Contains('@') ? email[..email.IndexOf('@')] : "User";

            return new(true, null, id, email, name);
        }
        catch (Exception)
        {
            return new(false, "Could not reach the sign-in service. Try again.");
        }
    }

    private static string ErrorText(JsonElement root)
    {
        foreach (var key in new[] { "error_description", "msg", "message", "error" })
            if (root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                return v.GetString()!;
        return "Request failed.";
    }
}
