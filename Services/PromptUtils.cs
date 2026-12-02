using System.Text;
using System.Text.RegularExpressions;
using PromptForge.Data;

namespace PromptForge.Services;

public record Segment(string Text, bool IsVariable);
public record DiffRow(int? LeftNum, string LeftText, string LeftType, int? RightNum, string RightText, string RightType);
public record DiffResult(List<DiffRow> Rows, int Added, int Removed);

public static partial class PromptUtils
{
    [GeneratedRegex(@"\{\{\s*([a-zA-Z0-9_.-]+)\s*\}\}")]
    private static partial Regex VarRegex();

    public static List<string> ExtractVariables(string template) =>
        VarRegex().Matches(template).Select(m => m.Groups[1].Value).Distinct().ToList();

    public static string Compile(string template, IReadOnlyDictionary<string, string> values) =>
        VarRegex().Replace(template, m =>
            values.TryGetValue(m.Groups[1].Value, out var v) && !string.IsNullOrWhiteSpace(v) ? v : m.Value);

    public static int EstimateTokens(string text) =>
        string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, (int)Math.Ceiling(text.Length / 4.0));

    /// <summary>Splits a template into plain / {{variable}} pieces for syntax highlighting.</summary>
    public static List<Segment> Split(string template)
    {
        var result = new List<Segment>();
        var last = 0;
        foreach (Match m in VarRegex().Matches(template))
        {
            if (m.Index > last) result.Add(new(template[last..m.Index], false));
            result.Add(new(m.Value, true));
            last = m.Index + m.Length;
        }
        if (last < template.Length) result.Add(new(template[last..], false));
        return result;
    }

    public static string BuildSystemPrompt(Agent agent, IEnumerable<Skill> skills)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {agent.Name}");
        if (!string.IsNullOrWhiteSpace(agent.Role)) sb.AppendLine($"Role: {agent.Role}");
        if (!string.IsNullOrWhiteSpace(agent.CustomInstructions))
            sb.AppendLine().AppendLine(agent.CustomInstructions.Trim());
        foreach (var s in skills)
            sb.AppendLine().AppendLine($"## Skill: {s.Title}").AppendLine().AppendLine(s.Markdown.Trim());
        return sb.ToString().TrimEnd();
    }

    /// <summary>LCS line diff, ported 1:1 from the Figma project's promptUtils.ts.</summary>
    public static DiffResult Diff(string leftRaw, string rightRaw)
    {
        var left = leftRaw.Split('\n');
        var right = rightRaw.Split('\n');
        int m = left.Length, n = right.Length;
        var dp = new int[m + 1, n + 1];
        for (int i = m - 1; i >= 0; i--)
            for (int j = n - 1; j >= 0; j--)
                dp[i, j] = left[i] == right[j] ? dp[i + 1, j + 1] + 1 : Math.Max(dp[i + 1, j], dp[i, j + 1]);

        var ops = new List<(char Type, string Text)>(); // '=' equal, '-' remove, '+' add
        int a = 0, b = 0;
        while (a < m && b < n)
        {
            if (left[a] == right[b]) { ops.Add(('=', left[a])); a++; b++; }
            else if (dp[a + 1, b] >= dp[a, b + 1]) ops.Add(('-', left[a++]));
            else ops.Add(('+', right[b++]));
        }
        while (a < m) ops.Add(('-', left[a++]));
        while (b < n) ops.Add(('+', right[b++]));

        var rows = new List<DiffRow>();
        int ln = 1, rn = 1, added = 0, removed = 0, idx = 0;
        while (idx < ops.Count)
        {
            if (ops[idx].Type == '=')
            {
                rows.Add(new(ln++, ops[idx].Text, "unchanged", rn++, ops[idx].Text, "unchanged"));
                idx++;
                continue;
            }
            var rem = new List<string>();
            var add = new List<string>();
            while (idx < ops.Count && ops[idx].Type != '=')
            {
                if (ops[idx].Type == '-') rem.Add(ops[idx].Text); else add.Add(ops[idx].Text);
                idx++;
            }
            for (int k = 0; k < Math.Max(rem.Count, add.Count); k++)
            {
                bool hasL = k < rem.Count, hasR = k < add.Count;
                if (hasL) removed++;
                if (hasR) added++;
                rows.Add(new(hasL ? ln++ : null, hasL ? rem[k] : "", hasL ? "removed" : "empty",
                             hasR ? rn++ : null, hasR ? add[k] : "", hasR ? "added" : "empty"));
            }
        }
        return new(rows, added, removed);
    }
}
