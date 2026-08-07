using Namaskar.Widget.Models;

namespace Namaskar.Widget.Services;

public sealed class WidgetSettings
{
    public double Left { get; set; } = 40;
    public double Top { get; set; } = 40;
    public double Scale { get; set; } = 1.0;
    public WidgetLanguage Language { get; set; } = WidgetLanguage.Nepali;
    public WidgetBackgroundMode BackgroundMode { get; set; } = WidgetBackgroundMode.DailyImage;
    public double BackgroundBlurRadius { get; set; } = 10;

    public string CityName { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}
