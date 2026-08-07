namespace Namaskar.Widget.Helpers;

/// <summary>Maps Open-Meteo's WMO weather codes to a display glyph.</summary>
internal static class WeatherIcons
{
    public static string GetGlyph(int weatherCode, bool isDay)
    {
        return weatherCode switch
        {
            0 => isDay ? "☀️" : "🌙",
            1 or 2 => isDay ? "🌤️" : "☁️",
            3 => "☁️",
            45 or 48 => "🌫️",
            51 or 53 or 55 or 56 or 57 => "🌦️",
            61 or 63 or 65 or 66 or 67 => "🌧️",
            71 or 73 or 75 or 77 => "🌨️",
            80 or 81 or 82 => "🌧️",
            85 or 86 => "🌨️",
            95 or 96 or 99 => "⛈️",
            _ => isDay ? "☀️" : "🌙",
        };
    }
}
