namespace PromptForge.Services;

public static class Ui
{
    public static string Accent(string accent) => accent switch
    {
        "emerald" => "border-emerald-500/30 bg-emerald-500/10 text-emerald-300",
        "cyan" => "border-cyan-500/30 bg-cyan-500/10 text-cyan-300",
        "amber" => "border-amber-500/30 bg-amber-500/10 text-amber-300",
        _ => "border-indigo-500/30 bg-indigo-500/10 text-indigo-300",
    };

    public static string Plural(int n, string word) => n == 1 ? word : word + "s";

    public static string[] ParseTags(string csv) =>
        csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
