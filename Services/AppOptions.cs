namespace PromptForge.Services;

/// <summary>Who is "logged in". Class project: one fixed user from .env.</summary>
public record AppOptions(Guid UserId, string DisplayName);
