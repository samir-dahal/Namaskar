using System.Net.Http;
using System.Text.Json;

namespace Namaskar.Widget.Services;

public sealed record WeatherReading(double TemperatureCelsius, int WeatherCode, bool IsDay);

/// <summary>
/// Fetches current conditions from Open-Meteo (no API key required) for a
/// manually-configured latitude/longitude.
/// </summary>
public sealed class WeatherService
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private readonly HttpClient _http = new() { Timeout = RequestTimeout };

    public async Task<WeatherReading?> GetCurrentWeatherAsync(double latitude, double longitude)
    {
        string url =
            $"https://api.open-meteo.com/v1/forecast?latitude={latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
            $"&longitude={longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
            "&current=temperature_2m,weather_code,is_day&timezone=auto";

        try
        {
            string json = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            var current = doc.RootElement.GetProperty("current");

            return new WeatherReading(
                current.GetProperty("temperature_2m").GetDouble(),
                current.GetProperty("weather_code").GetInt32(),
                current.GetProperty("is_day").GetInt32() == 1);
        }
        catch
        {
            return null;
        }
    }
}
