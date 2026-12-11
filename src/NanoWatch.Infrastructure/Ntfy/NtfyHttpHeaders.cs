using System.Text;

namespace NanoWatch.Infrastructure.Ntfy;

public static class NtfyHttpHeaders
{
    /// <summary>HttpClient rejects non-ASCII request header values; ntfy Title must be ASCII-safe.</summary>
    public static string ToAsciiHeaderValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (c is '\r' or '\n')
            {
                sb.Append(' ');
                continue;
            }

            sb.Append(c switch
            {
                '\u2014' or '\u2013' => '-',
                '\u2018' or '\u2019' => '\'',
                '\u201c' or '\u201d' => '"',
                '\u2026' => '.',
                _ when c <= 127 => c,
                _ => '?',
            });
        }

        return CollapseWhitespace(sb.ToString());
    }

    private static string CollapseWhitespace(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            return trimmed;
        }

        var sb = new StringBuilder(trimmed.Length);
        var previousSpace = false;
        foreach (var c in trimmed)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!previousSpace)
                {
                    sb.Append(' ');
                    previousSpace = true;
                }

                continue;
            }

            sb.Append(c);
            previousSpace = false;
        }

        return sb.ToString();
    }
}