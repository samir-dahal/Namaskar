namespace Namaskar.Widget.Models;

/// <summary>A single read-only cell in the widget's compact month-at-a-glance grid.</summary>
public sealed class MiniCalendarCell
{
    public string Text { get; init; } = string.Empty;
    public bool IsToday { get; init; }
    public bool IsDimmed { get; init; }
    public bool IsBlank { get; init; }
}
