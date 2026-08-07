using System.Text;

namespace Namaskar.Widget.Helpers;

/// <summary>
/// Converts a plain integer to Devanagari digits (U+0966-U+096F). Used only
/// for the "N days later" relative-offset counter in the events list -
/// that's a plain count, not calendar data, so unlike month/event names it
/// isn't something NepDate has a formatter for.
/// </summary>
internal static class DevanagariNumerals
{
    public static string Convert(int value)
    {
        var digits = value.ToString();
        var builder = new StringBuilder(digits.Length);
        foreach (char c in digits)
        {
            builder.Append((char)('०' + (c - '0')));
        }

        return builder.ToString();
    }
}
