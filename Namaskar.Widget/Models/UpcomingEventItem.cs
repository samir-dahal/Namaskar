namespace Namaskar.Widget.Models;

/// <summary>One line in the rolling 5-day upcoming-events list.</summary>
public sealed class UpcomingEventItem
{
    public string DateLabel { get; init; } = string.Empty;
    public string EventText { get; init; } = string.Empty;
    public string RelativeLabel { get; init; } = string.Empty;
    public bool IsPublicHoliday { get; init; }
}
