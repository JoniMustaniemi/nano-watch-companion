namespace NanoWatch.Application.Engine;

internal static class RulePatternMatcher
{
    public static bool Contains(string text, string pattern, bool caseSensitive)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            return false;
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        foreach (var part in pattern.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (text.Contains(part, comparison))
            {
                return true;
            }
        }

        return false;
    }
}