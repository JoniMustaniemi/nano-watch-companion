using System.Globalization;
using System.Text.RegularExpressions;

namespace NanoWatch.Application.Engine;

public static class OcrDigitParser
{
    private static readonly Regex DigitRun = new(@"\d{1,4}", RegexOptions.Compiled);

    /// <summary>
    /// Reads an unread-style count from OCR. No digits means 0 (empty inbox / no badge).
    /// When several numbers appear, the last 1–4 digit run is used (badge, not a timestamp).
    /// </summary>
    public static int ReadCount(string? ocrText)
    {
        if (string.IsNullOrWhiteSpace(ocrText))
        {
            return 0;
        }

        Match? last = null;
        foreach (Match match in DigitRun.Matches(ocrText))
        {
            last = match;
        }

        if (last is null)
        {
            return 0;
        }

        return int.TryParse(last.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n
            : 0;
    }
}